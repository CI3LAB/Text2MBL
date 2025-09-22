import json
import os
import re
from utils.coordinate import module_coordinate_extraction_for_positional, unit_coordinate_extraction_for_positional, room_coordinate_extraction_for_positional

# constructors for module
module_absolute = ['name', 'point', 'length', 'width']
module_relative = ["name", "module", "direction", "length", "width", "alignment", "offset_direction", "offset"]

# constructors for unit
unit_modules = ["name", "modules"]
unit_modules_direction = ["name", "modules", "direction", "dimensions"]

# constructors for room
room_unit = ["name", "unit", "regular"]
room_module_unit = ["name", "module", "unit", "regular"]
room_unit_direction = ["name", "unit", "direction", "dimension", "open"]
room_module_unit_direction = ["name", "module", "unit", "direction", "dimension", "open"]
room_unit_corner = ["name", "unit", "corner", "length", "width", "offset_direction", "offset", "open"]
room_module_unit_corner = ["name", "module", "unit", "corner", "length", "width", "offset_direction", "offset", "open"]
room_relative = ["name", "unit", "room", "direction", "length", "width", "alignment", "offset_direction", "offset", "open"]

# functions in utils
create_door_for_module = ["module", "direction", "alignment", "offset", "set", "set_dimension"]
create_door_for_mid_module = ["module", "direction", "set", "set_dimension"]
create_door_for_room = ["room", "direction", "alignment", "offset", "set", "set_dimension"]
create_door_for_mid_room = ["room", "direction", "set", "set_dimension"]
create_hole = ["module", "direction", "alignment", "offset", "dimension"]
merge_modules = ["modules"]
split_module = ["module", "direction", "ratio"]

# safe execute the function
def safe_execute(func, *args, **kwargs):
    try:
        return func(*args, **kwargs)
    except Exception:
        return None

# parse the parameters into dictionary
def parse_parametes(params_str, function_name):
    result = []
    current_param = ""
    depth = 0
    in_quotes = False

    for char in params_str:
        if char == '"' and (len(current_param) == 0 or current_param[-1] != '\\'):
            in_quotes = not in_quotes
            current_param += char
        elif char in '{[(<':
            depth += 1
            current_param += char
        elif char in '}])>':
            depth -= 1
            current_param += char
        elif char == ',' and depth == 0 and not in_quotes:
            result.append(current_param.strip())
            current_param = ""
        else:
            current_param += char

    if current_param.strip():
        result.append(current_param.strip())

    result = [res[1:-1] if res.startswith('"') and res.endswith('"') else res for res in result]

    if function_name == "new Module":
        if len(result) == len(module_absolute):
            params = {module_absolute[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(module_relative):
            params = {module_relative[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for Module constructor")
        return params

    elif function_name == "MergeModules":
        if len(result) == len(merge_modules):
            params = {merge_modules[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for MergeModules function")
        return params

    elif function_name == "SplitModule":
        if len(result) == len(split_module):
            params = {split_module[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for SplitModule function")
        return params

    elif function_name == "new Unit":
        if len(result) == len(unit_modules):
            params = {unit_modules[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(unit_modules_direction):
            params = {unit_modules_direction[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for Unit constructor")
        return params

    elif function_name == "new Room":
        if len(result) == len(room_unit):
            params = {room_unit[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(room_module_unit):
            params = {room_module_unit[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(room_unit_direction):
            params = {room_unit_direction[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(room_module_unit_direction):
            params = {room_module_unit_direction[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(room_unit_corner):
            params = {room_unit_corner[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(room_module_unit_corner):
            params = {room_module_unit_corner[i]: param.strip() for i, param in enumerate(result)}
        elif len(result) == len(room_relative):
            params = {room_relative[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for Room constructor")
        return params

    elif function_name == "CreateDoorForModule":
        if len(result) == len(create_door_for_module):
            params = {create_door_for_module[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for CreateDoorForModule function")
        return params

    elif function_name == "CreateDoorOnMidpointForModule":
        if len(result) == len(create_door_for_mid_module):
            params = {create_door_for_mid_module[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for CreateDoorOnMidpointForModule function")
        return params

    elif function_name == "CreateDoorForRoom":
        if len(result) == len(create_door_for_room):
            params = {create_door_for_room[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for CreateDoorForRoom function")
        return params

    elif function_name == "CreateDoorOnMidpointForRoom":
        if len(result) == len(create_door_for_mid_room):
            params = {create_door_for_mid_room[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for CreateDoorOnMidpointForRoom function")
        return params

    elif function_name == "CreateHole":
        if len(result) == len(create_hole):
            params = {create_hole[i]: param.strip() for i, param in enumerate(result)}
        else:
            raise ValueError("Invalid number of parameters for CreateHole function")
        return params

    else:
        raise ValueError(f"Unknown function name: {function_name}")

# parse a line of C# code to dictionary
def parse_csharp_line(code):
    # For constructor
    constructor_pattern = re.compile(r'(\w+)\s+(\w+)\s*=\s*new\s+(\w+)\((.*)\);')
    # For function
    function_pattern = re.compile(r'(\w+)\.(\w+)\((.*)\);')
    # For function with return value
    # function_with_return_pattern = re.compile(r'(\w+)\s+(\w+)\s*=\s*(\w+)\.(\w+)\((.*)\);')
    function_with_return_pattern = re.compile(r'(\w+(?:<\w+>)?)\s+(\w+)\s*=\s*(\w+)\.(\w+)\((.*)\);')
    # For assignment
    assignment_pattern = re.compile(r'(\w+)\s+(\w+)\s*=\s*(\w+)\[(\d+)\];')

    # match constructor
    constructor_match = constructor_pattern.match(code)
    if constructor_match:
        class_name = constructor_match.group(3)
        object_name = constructor_match.group(2)
        params_str = constructor_match.group(4)
        function_name = f"new {class_name}"
        result = {
            "function": function_name,
            "object": object_name,
            "parameters": parse_parametes(params_str, function_name)
        }
        return result

    function_match = function_pattern.match(code)
    if function_match:
        class_name = function_match.group(1)
        function_name = function_match.group(2)
        params_str = function_match.group(3)
        result = {
            "function": function_name,
            "parameters": parse_parametes(params_str, function_name)
        }
        return result

    function_with_return_match = function_with_return_pattern.match(code)
    if function_with_return_match:
        class_name = function_with_return_match.group(3)
        function_name = function_with_return_match.group(4)
        object_name = function_with_return_match.group(2)
        params_str = function_with_return_match.group(5)
        result = {
            "function": function_name,
            "object": object_name,
            "parameters": parse_parametes(params_str, function_name)
        }
        return result

    assignment_match = assignment_pattern.match(code)
    if assignment_match:
        object_name = assignment_match.group(2)
        source = assignment_match.group(3)
        index = assignment_match.group(4)
        result = {
            "function": "assignment",
            "source": source,
            "index": index,
            "object": object_name
        }
        return result

    raise ValueError("Invalid C# code format in parsing")

# program-level evaluation

def compare_code(golden, prediction):
    if len(golden) != len(prediction):
        return False
    golden = [line.lower().replace(" ", "").strip() for line in golden]
    prediction = [line.lower().replace(" ", "").strip() for line in prediction]

    for line in golden:
        if line not in prediction:
            return False
    return True

def pass_code_all(goldens, predictions):
    num_pass = 0
    for golden, prediction in zip(goldens, predictions):
        if compare_code(golden, prediction):
            num_pass += 1
    return num_pass / len(goldens)

def category_extraction(code):
    code_module = []
    code_unit = []
    code_room = []
    code_element = []
    for line in code:
        if "new module" in line.lower() or "splitmodule" in line.lower() or "mergemodules" in line.lower() or "new_modules" in line.lower():
            code_module.append(line)
        elif "new unit" in line.lower():
            code_unit.append(line)
        elif "new room" in line.lower():
            code_room.append(line)
        elif "createdoor" in line.lower() or "createhole" in line.lower():
            code_element.append(line)
        else:
            continue
    return code_module, code_unit, code_room, code_element

def pass_code_category(goldens, predictions):
    assert len(goldens) == len(predictions)

    golden_code_module = []
    golden_code_unit = []
    golden_code_room = []
    golden_code_element = []
    prediction_code_module = []
    prediction_code_unit = []
    prediction_code_room = []
    prediction_code_element = []

    for golden, prediction in zip(goldens, predictions):
        code_module, code_unit, code_room, code_element = category_extraction(golden)
        golden_code_module.append(code_module)
        golden_code_unit.append(code_unit)
        golden_code_room.append(code_room)
        golden_code_element.append(code_element)

        code_module, code_unit, code_room, code_element = category_extraction(prediction)
        prediction_code_module.append(code_module)
        prediction_code_unit.append(code_unit)
        prediction_code_room.append(code_room)
        prediction_code_element.append(code_element)

    pass_all = pass_code_all(goldens, predictions)
    pass_module = pass_code_all(golden_code_module, prediction_code_module)
    pass_unit = pass_code_all(golden_code_unit, prediction_code_unit)
    pass_room = pass_code_all(golden_code_room, prediction_code_room)
    pass_element = pass_code_all(golden_code_element, prediction_code_element)
    
    return {
        "pass_rate": pass_all,
        "pass_module_rate": pass_module,
        "pass_unit_rate": pass_unit,
        "pass_room_rate": pass_room,
        "pass_element_rate": pass_element
    }

def compile_code(prediction):
    for line in prediction:
        try:
            parse_csharp_line(line)
        except ValueError:
            return False
    return True

def compile_code_all(predictions):
    num_pass = 0
    for prediction in predictions:
        if compile_code(prediction):
            num_pass += 1
    return {"compile_rate": num_pass / len(predictions)}

# information-level evaluation

def compare_parameters(golden, prediction):
    for key in golden:
        if key not in prediction:
            return False
        if golden[key] != prediction[key]:
            return False
    return True

def information_extraction(code):
    instance_all_information = []
    instance_module_information = []
    instance_unit_information = []
    instance_room_information = []
    instance_element_information = []

    argument_all_information = []
    argument_module_information = []
    argument_unit_information = []
    argument_room_information = []
    argument_element_information = []

    for line in code:
        extracted = safe_execute(parse_csharp_line, line)
        if extracted is None:
            continue

        if "parameters" in extracted:
            extracted["parameters"] = {k.lower(): v.lower().replace(' ', '') if isinstance(v, str) else v
                        for k, v in extracted["parameters"].items()}

        # information extraction for module

        if extracted["function"] == "new Module":
            instance_info = ["new" + extracted["object"], extracted["parameters"]]
            instance_module_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in extracted["parameters"].items():
                argument_info = ["new" + extracted["object"], key+value]
                argument_module_information.append(argument_info)
                argument_all_information.append(argument_info)

        elif extracted["function"] == "SplitModule":
            instance_info = ["SplitModule", extracted["parameters"]]
            instance_module_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in extracted["parameters"].items():
                argument_info = ["SplitModule", key+value]
                argument_module_information.append(argument_info)
                argument_all_information.append(argument_info)

        elif extracted["function"] == "MergeModules":
            instance_info = ["MergeModules", extracted["parameters"]]
            instance_module_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in extracted["parameters"].items():
                argument_info = ["MergeModules", key+value]
                argument_module_information.append(argument_info)
                argument_all_information.append(argument_info)

        elif extracted["function"] == "assignment":
            assignment_param = {"source": extracted["source"], "index": extracted["index"], "object": extracted["object"]}
            instance_info = ["assignment" + extracted["index"], assignment_param]
            instance_module_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in assignment_param.items():
                argument_info = ["assignment" + extracted["index"], key+value]
                argument_module_information.append(argument_info)
                argument_all_information.append(argument_info)

        # information extraction for unit

        elif extracted["function"] == "new Unit":
            instance_info = ["new" + extracted["object"], extracted["parameters"]]
            instance_unit_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in extracted["parameters"].items():
                argument_info = ["new" + extracted["object"], key+value]
                argument_unit_information.append(argument_info)
                argument_all_information.append(argument_info)

        # information extraction for room

        elif extracted["function"] == "new Room":
            instance_info = ["new" + extracted["object"], extracted["parameters"]]
            instance_room_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in extracted["parameters"].items():
                argument_info = ["new" + extracted["object"], key+value]
                argument_room_information.append(argument_info)
                argument_all_information.append(argument_info)

        # information extraction for element

        elif "CreateDoor" in extracted["function"]:
            if "module" in extracted["parameters"]:
                carrier = extracted["parameters"]["module"]
            elif "room" in extracted["parameters"]:
                carrier = extracted["parameters"]["room"]
            else:
                continue
            if "direction" not in extracted["parameters"]:
                continue
            instance_info = [extracted["function"] + carrier + extracted["parameters"]["direction"], extracted["parameters"]]
            instance_element_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in extracted["parameters"].items():
                argument_info = [extracted["function"] + carrier + extracted["parameters"]["direction"], key+value]
                argument_element_information.append(argument_info)
                argument_all_information.append(argument_info)

        elif "CreateHole" in extracted["function"]:
            if "module" not in extracted["parameters"] or "direction" not in extracted["parameters"]:
                continue
            instance_info = [extracted["function"] + extracted["parameters"]["module"] + extracted["parameters"]["direction"] + extracted["parameters"]["alignment"], extracted["parameters"]]
            instance_element_information.append(instance_info)
            instance_all_information.append(instance_info)
            for key, value in extracted["parameters"].items():
                argument_info = [extracted["function"] + extracted["parameters"]["module"] + extracted["parameters"]["direction"] + extracted["parameters"]["alignment"], key+value]
                argument_element_information.append(argument_info)
                argument_all_information.append(argument_info)

    return instance_all_information, instance_module_information, instance_unit_information, instance_room_information, instance_element_information, argument_all_information, argument_module_information, argument_unit_information, argument_room_information, argument_element_information

def all_information_extraction(codes):
    all_instance_all_information = []
    all_instance_module_information = []
    all_instance_unit_information = []
    all_instance_room_information = []
    all_instance_element_information = []
    all_argument_all_information = []
    all_argument_module_information = []
    all_argument_unit_information = []
    all_argument_room_information = []
    all_argument_element_information = []

    for i, code in enumerate(codes):
        instance_all_information, instance_module_information, instance_unit_information, instance_room_information, instance_element_information, argument_all_information, argument_module_information, argument_unit_information, argument_room_information, argument_element_information = information_extraction(code)
        instance_all_information = [[i] + x for x in instance_all_information]
        instance_module_information = [[i] + x for x in instance_module_information]
        instance_unit_information = [[i] + x for x in instance_unit_information]
        instance_room_information = [[i] + x for x in instance_room_information]
        instance_element_information = [[i] + x for x in instance_element_information]
        argument_all_information = [[i] + x for x in argument_all_information]
        argument_module_information = [[i] + x for x in argument_module_information]
        argument_unit_information = [[i] + x for x in argument_unit_information]
        argument_room_information = [[i] + x for x in argument_room_information]
        argument_element_information = [[i] + x for x in argument_element_information]

        all_instance_all_information += instance_all_information
        all_instance_module_information += instance_module_information
        all_instance_unit_information += instance_unit_information
        all_instance_room_information += instance_room_information
        all_instance_element_information += instance_element_information
        all_argument_all_information += argument_all_information
        all_argument_module_information += argument_module_information
        all_argument_unit_information += argument_unit_information
        all_argument_room_information += argument_room_information
        all_argument_element_information += argument_element_information

    return all_instance_all_information, all_instance_module_information, all_instance_unit_information, all_instance_room_information, all_instance_element_information, all_argument_all_information, all_argument_module_information, all_argument_unit_information, all_argument_room_information, all_argument_element_information

def metric_information_instance(goldens, predictions):
    """
    :param goldens: [[index, name, parameters], ...]
    :param predictions: [[index, name, parameters], ...]
    :return: precision, recall, f1
    """
    num_gold = len(goldens)
    num_proposed = len(predictions)

    num_correct = 0
    for item in predictions:
        if not item:
            continue
        for pick in goldens:
            if item[0] == pick[0] and item[1] == pick[1] and compare_parameters(item[2], pick[2]):
                num_correct += 1
                break

    if num_proposed != 0:
        precision = num_correct / num_proposed
    else:
        precision = 0

    if num_gold != 0:
        recall = num_correct / num_gold
    else:
        recall = 0

    if precision + recall != 0:
        f1 = 2 * precision * recall / (precision + recall)
    else:
        f1 = 0

    return precision, recall, f1

def metric_information_argument(goldens, predictions):
    """
    :param goldens: [[index, name, key+value], ...]
    :param predictions: [[index, name, key+value], ...]
    :return: precision, recall, f1
    """

    num_gold = len(goldens)
    num_proposed = len(predictions)

    num_correct = 0
    for item in predictions:
        if not item:
            continue
        for pick in goldens:
            if item[0] == pick[0] and item[1] == pick[1] and item[2] == pick[2]:
                num_correct += 1
                break

    if num_proposed != 0:
        precision = num_correct / num_proposed
    else:
        precision = 0

    if num_gold != 0:
        recall = num_correct / num_gold
    else:
        recall = 0

    if precision + recall != 0:
        f1 = 2 * precision * recall / (precision + recall)
    else:
        f1 = 0

    return precision, recall, f1

def metric_information(golden_codes, prediction_codes):
    golden_all_instance_all_information, golden_all_instance_module_information, golden_all_instance_unit_information, golden_all_instance_room_information, golden_all_instance_element_information, golden_all_argument_all_information, golden_all_argument_module_information, golden_all_argument_unit_information, golden_all_argument_room_information, golden_all_argument_element_information = all_information_extraction(golden_codes)
    prediction_all_instance_all_information, prediction_all_instance_module_information, prediction_all_instance_unit_information, prediction_all_instance_room_information, prediction_all_instance_element_information, prediction_all_argument_all_information, prediction_all_argument_module_information, prediction_all_argument_unit_information, prediction_all_argument_room_information, prediction_all_argument_element_information = all_information_extraction(prediction_codes)

    # instance-level evaluation
    instance_precision, instance_recall, instance_f1 = metric_information_instance(golden_all_instance_all_information, prediction_all_instance_all_information)
    module_precision, module_recall, module_f1 = metric_information_instance(golden_all_instance_module_information, prediction_all_instance_module_information)
    unit_precision, unit_recall, unit_f1 = metric_information_instance(golden_all_instance_unit_information, prediction_all_instance_unit_information)
    room_precision, room_recall, room_f1 = metric_information_instance(golden_all_instance_room_information, prediction_all_instance_room_information)
    element_precision, element_recall, element_f1 = metric_information_instance(golden_all_instance_element_information, prediction_all_instance_element_information)

    # argument-level evaluation
    argument_precision, argument_recall, argument_f1 = metric_information_argument(golden_all_argument_all_information, prediction_all_argument_all_information)
    module_argument_precision, module_argument_recall, module_argument_f1 = metric_information_argument(golden_all_argument_module_information, prediction_all_argument_module_information)
    unit_argument_precision, unit_argument_recall, unit_argument_f1 = metric_information_argument(golden_all_argument_unit_information, prediction_all_argument_unit_information)
    room_argument_precision, room_argument_recall, room_argument_f1 = metric_information_argument(golden_all_argument_room_information, prediction_all_argument_room_information)
    element_argument_precision, element_argument_recall, element_argument_f1 = metric_information_argument(golden_all_argument_element_information, prediction_all_argument_element_information)

    return {
        "instance_precision": instance_precision,
        "instance_recall": instance_recall,
        "instance_f1": instance_f1,
        "module_instance_precision": module_precision,
        "module_instance_recall": module_recall,
        "module_instance_f1": module_f1,
        "unit_instance_precision": unit_precision,
        "unit_instance_recall": unit_recall,
        "unit_instance_f1": unit_f1,
        "room_instance_precision": room_precision,
        "room_instance_recall": room_recall,
        "room_instance_f1": room_f1,
        "element_instance_precision": element_precision,
        "element_instance_recall": element_recall,
        "element_instance_f1": element_f1,
        "argument_precision": argument_precision,
        "argument_recall": argument_recall,
        "argument_f1": argument_f1,
        "module_argument_precision": module_argument_precision,
        "module_argument_recall": module_argument_recall,
        "module_argument_f1": module_argument_f1,
        "unit_argument_precision": unit_argument_precision,
        "unit_argument_recall": unit_argument_recall,
        "unit_argument_f1": unit_argument_f1,
        "room_argument_precision": room_argument_precision,
        "room_argument_recall": room_argument_recall,
        "room_argument_f1": room_argument_f1,
        "element_argument_precision": element_argument_precision,
        "element_argument_recall": element_argument_recall,
        "element_argument_f1": element_argument_f1
    }

# coordinate-level evaluation

def parse_coordinate(str):
    pattern = r'\[(.*?)\|x coordinate=([-+]?\d+\.?\d*)\|y coordinate=([-+]?\d+\.?\d*)\|length=([-+]?\d+\.?\d*)\|width=(\d+\.?\d*)\]'
    coordinates = re.findall(pattern, str)
    dict_list = {}
    if not coordinates:
        return dict_list
    for coordinate in coordinates:
        bbox = [float(coordinate[1]), float(coordinate[2]), float(coordinate[3]), float(coordinate[4])]
        dict_list[coordinate[0]] = bbox
    return dict_list

def parse_coordinate_str(coordinate_str):
    try:
        coordinate_str = coordinate_str.split("MODULE:\n")[1].strip()
        splits = coordinate_str.split("UNIT:\n")
        module_str = splits[0].strip()
        coordinate_str = splits[1].strip()
        splits = coordinate_str.split("ROOM:\n")
        unit_str = splits[0].strip()
        room_str = splits[1].strip()
    except:
        return {}, {}, {}

    module_dict = parse_coordinate(module_str)
    unit_dict = parse_coordinate(unit_str)
    room_dict = parse_coordinate(room_str)

    return module_dict, unit_dict, room_dict

def get_code_coordinate(code):
    module_dict = {}
    unit_dict = {}
    room_dict = {}

    parsed_lines = []
    for line in code:
        try:
            parsed_line = parse_csharp_line(line)
            if parsed_line:
                parsed_lines.append(parsed_line)
        except ValueError:
            continue

    modules_locations = safe_execute(module_coordinate_extraction_for_positional, parsed_lines)
    units_locations = safe_execute(unit_coordinate_extraction_for_positional, parsed_lines, modules_locations)
    rooms_locations = safe_execute(room_coordinate_extraction_for_positional, parsed_lines, modules_locations, units_locations)

    if modules_locations:
        for locations in modules_locations:
            module_dict[locations["name"].lower()] = [locations["left_bottom_x"], locations["left_bottom_y"], locations["length"], locations["width"]]
    if units_locations:
        for locations in units_locations:
            unit_dict[locations["name"].lower()] = [locations["left_bottom_x"], locations["left_bottom_y"], locations["length"], locations["width"]]
    if rooms_locations:
        for locations in rooms_locations:
            room_dict[locations["name"].lower()] = [locations["left_bottom_x"], locations["left_bottom_y"], locations["length"], locations["width"]]

    return module_dict, unit_dict, room_dict

def calculate_in_un(box1, box2):
    if box2[0] == box2[1] == box2[2] == box2[3] == 0:
        return 0, box2[2] * box2[3]

    x1 = max(box1[0], box2[0])
    y1 = max(box1[1], box2[1])
    x2 = min(box1[0] + box1[2], box2[0] + box2[2])
    y2 = min(box1[1] + box1[3], box2[1] + box2[3])

    intersection = max(x2 - x1, 0) * max(y2 - y1, 0)

    area1 = box1[2] * box1[3]
    area2 = box2[2] * box2[3]

    union = area1 + area2 - intersection

    return intersection, union

def calculate_in_un_dict(golden_dict, prediction_dict):
    golden_module_dict = golden_dict[0]
    golden_unit_dict = golden_dict[1]
    golden_room_dict = golden_dict[2]
    prediction_module_dict = prediction_dict[0]
    prediction_unit_dict = prediction_dict[1]
    prediction_room_dict = prediction_dict[2]

    module_intersection = 0
    module_union = 0
    for key in golden_module_dict:
        if key not in prediction_module_dict:
            continue
        intersection, union = calculate_in_un(golden_module_dict[key], prediction_module_dict[key])
        module_intersection += intersection
        module_union += union

    unit_intersection = 0
    unit_union = 0
    for key in golden_unit_dict:
        if key not in prediction_unit_dict:
            continue
        intersection, union = calculate_in_un(golden_unit_dict[key], prediction_unit_dict[key])
        unit_intersection += intersection
        unit_union += union

    room_intersection = 0
    room_union = 0
    for key in golden_room_dict:
        if key not in prediction_room_dict:
            continue
        intersection, union = calculate_in_un(golden_room_dict[key], prediction_room_dict[key])
        room_intersection += intersection
        room_union += union

    return module_intersection, module_union, unit_intersection, unit_union, room_intersection, room_union

def calculate_coordinate(golden_dicts, prediction_dicts):
    all_intersection = 0
    all_union = 0
    all_module_intersection = 0
    all_module_union = 0
    all_unit_intersection = 0
    all_unit_union = 0
    all_room_intersection = 0
    all_room_union = 0

    for golden_dict, prediction_dict in zip(golden_dicts, prediction_dicts):
        module_intersection, module_union, unit_intersection, unit_union, room_intersection, room_union = calculate_in_un_dict(golden_dict, prediction_dict)
        all_intersection += module_intersection + unit_intersection + room_intersection
        all_union += module_union + unit_union + room_union
        all_module_intersection += module_intersection
        all_module_union += module_union
        all_unit_intersection += unit_intersection
        all_unit_union += unit_union
        all_room_intersection += room_intersection
        all_room_union += room_union

    micro_iou = all_intersection / all_union
    macro_iou = (all_module_intersection + all_unit_intersection + all_room_intersection) / (all_module_union + all_unit_union + all_room_union)
    module_iou = all_module_intersection / all_module_union
    unit_iou = all_unit_intersection / all_unit_union
    room_iou = all_room_intersection / all_room_union

    return micro_iou, macro_iou, module_iou, unit_iou, room_iou

def metric_coordinate_for_code(golden_codes, prediction_codes):
    golden_dicts = []
    prediction_dicts = []

    for golden_code, prediction_code in zip(golden_codes, prediction_codes):
        golden_dict = get_code_coordinate(golden_code)
        prediction_dict = get_code_coordinate(prediction_code)
        golden_dicts.append(golden_dict)
        prediction_dicts.append(prediction_dict)

    micro_iou, macro_iou, module_iou, unit_iou, room_iou = calculate_coordinate(golden_dicts, prediction_dicts)

    return {
        "micro_iou": micro_iou,
        "macro_iou": macro_iou,
        "module_iou": module_iou,
        "unit_iou": unit_iou,
        "room_iou": room_iou
    }

def metric_coordinate_for_str(golden_strs, prediction_strs):
    golden_dicts = []
    prediction_dicts = []

    for golden_str, prediction_str in zip(golden_strs, prediction_strs):
        golden_dict = parse_coordinate_str(golden_str)
        prediction_dict = parse_coordinate_str(prediction_str)
        golden_dicts.append(golden_dict)
        prediction_dicts.append(prediction_dict)

    micro_iou, macro_iou, module_iou, unit_iou, room_iou = calculate_coordinate(golden_dicts, prediction_dicts)

    return {
        "micro_iou": micro_iou,
        "macro_iou": macro_iou,
        "module_iou": module_iou,
        "unit_iou": unit_iou,
        "room_iou": room_iou
    }
