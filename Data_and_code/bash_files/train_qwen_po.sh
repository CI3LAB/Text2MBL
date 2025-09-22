#!/bin/bash
DATA_PATH='../data/dataset/positional'
MODEL_TYPE='qwen'
OUTPUT_TYPE='code'
ARGUMENT_TYPE='positional'
MODEL_PATH='../../../pretrained_models/Qwen2.5-Coder-3B-Instruct'
PRETRAINED_MODEL_PATH="../output_code/pretrained_model"
LOGGING_PATH='../log'
OUTPUT_PATH='../positional_output_code_qwen_coder_3b'

for seed in 1
do
    CUDA_VISIBLE_DEVICES='0' python ../run.py \
    --data_path $DATA_PATH \
    --model_type $MODEL_TYPE \
    --output_type $OUTPUT_TYPE \
    --argument_type $ARGUMENT_TYPE \
    --model_path $MODEL_PATH \
    --logging_path $LOGGING_PATH \
    --output_path $OUTPUT_PATH \
    --do_train \
    --seed $seed \
    --num_epochs 5 \
    --learning_rate 3e-4 \
    --max_input_length 800 \
    --max_output_length 1600 \
    --per_device_train_batch_size 2 \
    --gradient_accumulation_steps 2 \
    --per_device_eval_batch_size 32
done
