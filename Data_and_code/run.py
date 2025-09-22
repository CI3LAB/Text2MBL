import pandas as pd
import numpy as np
from transformers import DataCollatorForSeq2Seq, Trainer, TrainingArguments, AutoModelForSeq2SeqLM, AutoTokenizer, AutoModelForCausalLM, set_seed
from datasets import Dataset
from peft import LoraConfig, TaskType, get_peft_model, PeftModel
import argparse
import random
import torch
import math
import json
import os
import re
import difflib
from tqdm import tqdm

def seed_everything(seed):
    set_seed(seed)
    random.seed(seed)
    np.random.seed(seed)
    torch.manual_seed(seed)
    if torch.cuda.is_available():
        torch.cuda.manual_seed_all(seed)

def prepare_dataset(args):
    if args.mixed_type != "none":
        origin_list = json.load(open(os.path.join(args.data_path, "train.json"), "r"))
        if args.sample_ratio < 1.0:
            origin_list = random.sample(origin_list, int(len(origin_list) * args.sample_ratio))
        added_num = int(len(origin_list) * args.mixed_times)
        if args.mixed_type == "partial":
            if args.argument_type == "positional":
                partial_path = "../data/dataset/partial_positional_gpt"
            else:
                partial_path = "../data/dataset/partial_gpt"
            added_list = json.load(open(os.path.join(partial_path, "train_10.json"), "r"))
            added_list = random.sample(added_list, added_num)
        else:
            if args.argument_type == "positional":
                full_path = "../data/dataset/full_positional_gpt"
            else:
                full_path = "../data/dataset/full_gpt"
            added_list = json.load(open(os.path.join(full_path, "train.json"), "r"))
            added_list = random.sample(added_list, added_num)
        train_list = origin_list + added_list
        random.shuffle(train_list)
        train_dataset = Dataset.from_list(train_list)
    else:
        if args.partial == 0:
            train_dataset = Dataset.from_list(json.load(open(os.path.join(args.data_path, "train.json"), "r")))
        else:
            train_file = "train_{}.json".format(args.partial)
            train_dataset = Dataset.from_list(json.load(open(os.path.join(args.data_path, train_file), "r")))
        if args.sample_ratio < 1.0:
            train_dataset = train_dataset.shuffle(seed=args.seed).select(range(int(len(train_dataset) * args.sample_ratio)))
        # dev_dataset = Dataset.from_list(json.load(open(os.path.join(data_path, "dev.json"), "r")))
        # test_dataset = Dataset.from_list(json.load(open(os.path.join(data_path, "test.json"), "r")))
        # return train_dataset, dev_dataset, test_dataset
    return train_dataset

def lora_setting(model):
    config = LoraConfig(
        task_type=TaskType.CAUSAL_LM,
        target_modules=["q_proj", "k_proj", "v_proj", "o_proj", "gate_proj", "up_proj", "down_proj"],
        inference_mode=False,
        r=64,
        lora_alpha=64,
        lora_dropout=0.1
    )
    model = get_peft_model(model, config)
    return model

def load_model(model_path, mode, model_type, pretrained_model_path=None):
    if model_type == "qwen":
        tokenizer = AutoTokenizer.from_pretrained(model_path, use_fast=False, trust_remote_code=True)
        model = AutoModelForCausalLM.from_pretrained(model_path, device_map="auto", torch_dtype=torch.bfloat16)
        if mode == "train":
            model.enable_input_require_grads()
            if not pretrained_model_path:
                model = lora_setting(model)
            else:
                model = PeftModel.from_pretrained(model, model_id=pretrained_model_path)
        if pretrained_model_path and mode == "eval":
            model = PeftModel.from_pretrained(model, model_id=pretrained_model_path)
        # model = None
    else:
        raise ValueError(f"Unsupported model type: {model_type}")
    return tokenizer, model

def tokenize_dataset(tokenizer, dataset, max_input_length, max_output_length, model_type, output_type):
    def process_func_qwen(example, max_input_length=max_input_length, max_output_length=max_output_length):
        input_ids, attention_mask, labels = [], [], []
        instruction = tokenizer(f"<|im_start|>system\nPlease transform the given description into a code-implemented modular building layout<|im_end|>\n<|im_start|>user\n{example['description']}<|im_end|>\n<|im_start|>assistant\n", add_special_tokens=False)
        if output_type == "code":
            target = example["code"]
        elif output_type == "coordinate":
            target = example["coordinate"]
        else:
            raise ValueError(f"Unsupported output type: {output_type}")
        response = tokenizer(f"{target}", add_special_tokens=False)
        input_ids = instruction["input_ids"] + response["input_ids"] + [tokenizer.pad_token_id]
        attention_mask = instruction["attention_mask"] + response["attention_mask"] + [1]
        labels = [-100] * len(instruction["input_ids"]) + response["input_ids"] + [tokenizer.pad_token_id]
        max_length = max_input_length + max_output_length
        if len(input_ids) > max_length:
            input_ids = input_ids[:max_length]
            attention_mask = attention_mask[:max_length]
            labels = labels[:max_length]
        return {
            "input_ids": input_ids,
            "attention_mask": attention_mask,
            "labels": labels
        }

    if model_type == "qwen":
        dataset = dataset.map(process_func_qwen, remove_columns=dataset.column_names)
    else:
        raise ValueError(f"Unsupported model type: {model_type}")
    return dataset

def text_stripper(text_list):
    for i in range(len(text_list)):
        for j in range(len(text_list[i])):
            text_list[i][j] = text_stripper_single(text_list[i][j])
    return text_list

def text_stripper_single(text):
    text = re.sub(r" +", " ", text)
    text = re.sub(r"\n+", "\n", text)
    return text.strip()

def get_stat(code):
    module_num = 0
    unit_num = 0
    room_num = 0
    element_num = 0
    for cc in code:
        if "new Module" in cc:
            module_num += 1
        elif "SplitModule" in cc:
            module_num += 1
        elif "new Unit" in cc:
            unit_num += 1
        elif "new Room" in cc:
            room_num += 1
        elif "CreateDoor" in cc or "CreateHole" in cc:
            element_num += 1
    return module_num, unit_num, room_num, element_num

def get_difference(str1, str2):
    diff = list(difflib.ndiff(str1, str2))
    if len(str1) > len(str2):
        added = [d[2:] for d in diff if d.startswith('- ')]
    else:
        added = [d[2:] for d in diff if d.startswith('+ ')]
    return ''.join(added).strip(' ,')

def replace_one_module_unit(code, label, argument_type):
    module_num, unit_num, room_num, element_num = get_stat(code)
    if module_num == 1 and unit_num == 1:
        if argument_type == "positional":
            gd = "module"
        else:
            gd = "module: module"
        for i, line in enumerate(code):
            if "new Room" in line:
                diff = get_difference(line, label[i])
                if diff == gd:
                    code[i] = label[i]
        return code
    else:
        return code

def batch_replace_one_module_unit(code_list, label_list, argument_type):
    new_code_list = []
    for i in range(len(code_list)):
        try:
            new_code = replace_one_module_unit(code_list[i], label_list[i], argument_type)
            new_code_list.append(new_code)
        except Exception as e:
            new_code_list.append(code_list[i])
    return new_code_list

def compute_metrics(predictions, labels, mode, model_type, output_type, argument_type):
    if  output_type == "code":
        predictions = [prediction.split("\n") for prediction in predictions]
        labels = [label.split("\n") for label in labels]

        predictions = text_stripper(predictions)
        labels = text_stripper(labels)

        predictions = batch_replace_one_module_unit(predictions, labels, argument_type)

        if argument_type == "named":
            from utils.metrics import compile_code_all, pass_code_category, metric_information, metric_coordinate_for_code, metric_coordinate_for_str
        elif argument_type == "positional":
            from utils.metrics_positional import compile_code_all, pass_code_category, metric_information, metric_coordinate_for_code, metric_coordinate_for_str
        else:
            raise ValueError(f"Unsupported argument type: {argument_type}")

        if mode == "train":
            information_metrics = metric_information(predictions, labels)
            return information_metrics

        compile_metric = compile_code_all(predictions)
        pass_metric = pass_code_category(labels, predictions)
        information_metrics = metric_information(labels, predictions)
        coordinate_metrics = metric_coordinate_for_code(labels, predictions)

        all_metrics = {k: v for d in [compile_metric, pass_metric, information_metrics, coordinate_metrics] for k, v in d.items()}

    elif output_type == "coordinate":
        from utils.metrics import metric_coordinate_for_str

        predictions = [text_stripper_single(prediction) for prediction in predictions]
        labels = [text_stripper_single(label) for label in labels]

        all_metrics = metric_coordinate_for_str(labels, predictions)

    return all_metrics

def train(args):
    # train_dataset, dev_dataset, test_dataset = prepare_dataset(args) # independent validation
    train_dataset = prepare_dataset(args)
    tokenizer, model = load_model(args.model_path, "train", args.model_type, args.pretrained_model_path)

    train_dataset = tokenize_dataset(tokenizer, train_dataset, args.max_input_length, args.max_output_length, args.model_type, args.output_type)
    # dev_dataset = tokenize_dataset(tokenizer, dev_dataset, args.max_input_length, args.max_output_length, args.model_type, args.output_type)
    # test_dataset = tokenize_dataset(tokenizer, test_dataset, args.max_input_length, args.max_output_length, args.model_type, args.output_type)

    if args.model_type == "qwen":
        training_args = TrainingArguments(
            output_dir=args.output_path,
            # evaluation_strategy='epoch',
            save_strategy='epoch',
            save_total_limit=5,
            learning_rate=args.learning_rate,
            num_train_epochs=args.num_epochs,
            per_device_train_batch_size=args.per_device_train_batch_size,
            gradient_accumulation_steps=args.gradient_accumulation_steps,
            # per_device_eval_batch_size=args.per_device_eval_batch_size,
            logging_dir=args.logging_path,
            seed=args.seed,
            gradient_checkpointing=True,
            logging_strategy='epoch',
            # load_best_model_at_end=True,
            # metric_for_best_model='argument_f1',
            # greater_is_better=True
        )

        trainer = Trainer(
            model=model,
            args=training_args,
            train_dataset=train_dataset,
            # eval_dataset=dev_dataset,
            data_collator=DataCollatorForSeq2Seq(tokenizer=tokenizer, padding=True),
            # compute_metrics=lambda p: compute_metrics(p.predictions, p.label_ids, "train", args.model_type, args.output_type, args.argument_type)
        )

        trainer.train()

def evaluate(args):
    if args.model_type == "qwen":
        model_path_name = "checkpoint-1"
        model_name = os.path.join(args.output_path, model_path_name)
    else:
        raise ValueError(f"Unsupported model type: {args.model_type}")
    tokenizer, model = load_model(args.model_path, "eval", args.model_type, model_name)
    model.eval()

    test_dataset = Dataset.from_list(json.load(open(os.path.join(args.data_path, "test.json"), "r")))

    if args.model_type == "qwen":
        prompt = "<|im_start|>system\nPlease transform the given description into a code-implemented modular building layout<|im_end|>\n<|im_start|>user\n{}<|im_end|>\n<|im_start|>assistant\n"

        all_responses = []
        if args.output_type == "code":
            all_labels = [d["code"] for d in test_dataset]
        elif args.output_type == "coordinate":
            all_labels = [d["coordinate"] for d in test_dataset]
        else:
            raise ValueError(f"Unsupported output type: {args.output_type}")

        # test_file_name = 'test_results_{}'.format(args.seed)
        # if args.mixed_type != "none":
        #     test_file_name += "_{}_{}".format(args.mixed_type, args.mixed_times)
        # if args.partial != 0:
        #     test_file_name += "_partial_{}".format(args.partial)
        # if args.sample_ratio != 1.0:
        #     test_file_name += "_sample_{}".format(args.sample_ratio)
        # test_file_name += ".json"

        # with open(os.path.join(args.output_path, test_file_name), 'r') as f:
        #     all_responses = json.load(f)

        with torch.no_grad():
            for example in tqdm(test_dataset):
                model_inputs = tokenizer([prompt.format(example["description"])], return_tensors="pt").to("cuda")
                generated_ids = model.generate(
                    model_inputs.input_ids,
                    max_new_tokens=args.max_output_length,
                    do_sample=False,  # Greedy search
                    temperature=0
                )
                generated_ids = [
                    output_ids[len(input_ids):] for input_ids, output_ids in zip(model_inputs.input_ids, generated_ids)
                ]
                response = tokenizer.batch_decode(generated_ids, skip_special_tokens=True)[0]
                all_responses.append(response)

        test_file_name = 'test_results_{}'.format(args.seed)
        if args.mixed_type != "none":
            test_file_name += "_{}_{}".format(args.mixed_type, args.mixed_times)
        if args.partial != 0:
            test_file_name += "_partial_{}".format(args.partial)
        if args.sample_ratio != 1.0:
            test_file_name += "_sample_{}".format(args.sample_ratio)
        test_file_name += ".json"

        with open(os.path.join(args.output_path, test_file_name), 'w') as f:
            json.dump(all_responses, f, indent=4)

        test_results = compute_metrics(all_responses, all_labels, "eval", args.model_type, args.output_type, args.argument_type)

    f1_str = '***** Predict Result for Dataset {} Seed {} '.format(args.data_path, args.seed)
    if args.mixed_type != "none":
        f1_str += 'Mixed Type {} Mixed Times {} '.format(args.mixed_type, args.mixed_times)
    if args.partial != 0:
        f1_str += 'Partial Type {} '.format(args.partial)
    if args.sample_ratio != 1.0:
        f1_str += 'Sample Ratio {} '.format(args.sample_ratio)

    f1_str += '*****\n'

    for key, value in test_results.items():
        f1_str += f'[{key}]\t{value:.4f}\n'
    f1_str += '\n'

    with open(args.output_path + '/eval_results.txt', 'a') as f:
        f.write(f1_str)

    print(f1_str)

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Command line interface.")
    parser.add_argument("--data_path", type=str, required=True, help="Path to the dataset directory")
    parser.add_argument("--model_path", type=str, required=True, help="Path to the model directory")
    parser.add_argument("--model_type", type=str, required=True, help="Type of the model, e.g., 'qwen', etc.")
    parser.add_argument("--output_type", type=str, default="code", help="Output format for predictions")
    parser.add_argument("--argument_type", type=str, default="named", help="Type of argument to be generated: named or positional")
    parser.add_argument("--mixed_type", type=str, default="none", help="Type of mixed data used: none, partial, or full")
    parser.add_argument("--mixed_times", type=int, default=0, help="Number of times to mix data")
    parser.add_argument("--partial", type=int, default=0, help="Using partially synthetic data")
    parser.add_argument("--sample_ratio", type=float, default=1.0, help="Sample ratio for training data")
    parser.add_argument("--output_path", type=str, required=True, help="Path to the output directory")
    parser.add_argument("--max_input_length", type=int, default=800, help="Max sequence length")
    parser.add_argument("--max_output_length", type=int, default=1600, help="Max target length")
    parser.add_argument("--num_epochs", type=int, default=10, help="Number of training epochs")
    parser.add_argument("--learning_rate", type=float, default=3e-4, help="Learning rate")
    parser.add_argument("--per_device_train_batch_size", type=int, default=4, help="Batch size for training")
    parser.add_argument("--gradient_accumulation_steps", type=int, default=2, help="Gradient accumulation steps")
    parser.add_argument("--per_device_eval_batch_size", type=int, default=16, help="Batch size for evaluation")
    parser.add_argument("--logging_path", type=str, default="./logs", help="Logging directory")
    parser.add_argument("--pretrained_model_path", type=str, default=None, help="Path to the pretrained model directory")
    parser.add_argument("--do_train", action="store_true", help="Whether to perform training")
    parser.add_argument("--do_eval", action="store_true", help="Whether to perform evaluation")
    parser.add_argument("--seed", type=int, default=1, help="Random seed.")
    args = parser.parse_args()

    seed_everything(args.seed)

    if args.do_train:
        train(args)
    if args.do_eval:
        evaluate(args)
