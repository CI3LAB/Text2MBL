import json
import os
import re
import random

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

# category to natural language template
module_absolute_template = ["Create {name} with a length of {length} and a width of {width}.",
                            "{name} has dimensions of {length}mm by {width}mm.",
                            "{name} is {length}mm long and {width}mm wide.",
                            "Generate {name} with dimensions {length}mm * {width}mm.",
                            "{name} extends {length} in length and {width} in width."]

module_relative_default_template = ["{name} is located to the {direction} of {module}, with a length of {length}mm and a width of {width}mm.",
                                    "{name} sits on {module}'s {direction} side, with dimensions of {length} * {width}.",
                                    "{name} is {length}mm long and {width}mm wide, located to the {direction} of {module}.",
                                    "{name} is to the {direction} of {module}, {length}mm by {width}mm.",
                                    "{name} is positioned {direction} of {module}, measuring {length} in length and {width} in width."]
module_relative_alignment_template = ["{name} is positioned {direction} of {module} and aligned at the {alignment} wall, measuring {length} in length and {width} in width.",
                                      "{name} ({length}mm * {width}mm) is {direction} of {module} and lined up at the {alignment} end.",
                                      "{name} is aligned to the {alignment} on {module}'s {direction} side, measuring {length} in length and {width} in width.",
                                      "{name}, measuring {length} by {width}, is situated {direction} of {module} against {alignment}.",
                                      "To the {direction} of {module} leaning to the {alignment}, there is {name} sizing {length}mm by {width}mm."]
module_relative_offset_template = ["{name} is {length} mm long and {width} mm wide and sits {offset} mm {offset_direction} of the {alignment}ern wall of {module}, to the {direction}.",
                                   "{name} is located to the {direction} of {module}, measuring {length} in length and {width} in width, positioned {offset}mm {offset_direction}ward from {module}'s {alignment} wall.",
                                   "{name} is {direction} of {module}, {offset} {offset_direction} from {alignment} edge, {length}*{width}.",
                                   "{name} (measuring {length} by {width}) sits on the {direction} side of {module}, starting {offset}mm {offset_direction}ward from the {alignment} wall.",
                                   "To the {direction} of {module}, there is {name} sizing {length}mm by {width}mm, {offset}mm {offset_direction} of the {alignment}ern wall."]

unit_modules_template = ["Create {name} that contains {modules}.",
                         "Instantiate {name} with: {modules}.",
                         "Define {name} comprising {modules}.",
                         "Generate {name} which includes: {modules}.",
                         "Build {name} that is assembled from {modules}."]
unit_modules_direction_template = ["The {direction}ern {dimensions} of {modules} forms {name}.",
                                   "The {direction}ern side of {modules}, measuring {dimensions}, forms {name}.",
                                   "{name} occupying the {direction}ern {dimensions} portion of {modules}.",
                                   "The {direction}ern section of {modules}, which is {dimensions} dimension, is {name}.",
                                   "{name} comprises {modules}, arranged in the {direction} and dimensioned as {dimensions}."]

room_unit_template = ["{unit} contains {name}.",
                      "{unit} has {name}.",
                      "{unit} features {name}.",
                      "{name} is in {unit}.",
                      "{name} is included in {unit}."]
room_unit_noregular_template = ["The remaining space in {unit} is designated as the {name}.",
                                "The remaining area of {unit} is set as the {name}.",
                                "The rest of the {unit} makes up {name}.",
                                "The remaining part of the {unit} constitutes {name}.",
                                "The remainder of the {unit} forms {name}."]
room_module_unit_template = ["{module} contains {name}.",
                             "{module} has {name}.",
                             "{module} features {name}.",
                             "{name} is in {module}.",
                             "{name} is included in {module}."]
room_module_unit_noregular_template = ["The remaining space in {module} is designated as the {name}.",
                                       "The remaining area of {module} is set as the {name}.",
                                       "The rest of the {module} makes up {name}.",
                                       "The remaining part of the {module} constitutes {name}.",
                                       "The remainder of the {module} forms {name}."]

room_unit_direction_template = ["In the {direction} of {unit}, {dimension}mm is [open] {name}[, featuring an open design].",
                                "In {unit}, the area {dimension} mm from the {direction} is [open] {name}[, featuring an open design].",
                                "[open] {name} is located in the {direction} of {unit}, occupying {dimension}[, featuring an open design].",
                                "Inside {unit}, there is [open] {name} to the {direction}, measuring {dimension}mm[, featuring an open design].",
                                "The area in the {direction} of {unit} ({dimension}) is [open] {name}[, featuring an open design]."]
room_module_unit_direction_template = ["In the {direction} of {module}, {dimension}mm is [open] {name}[, featuring an open design].",
                                       "In {module}, the area {dimension} mm from the {direction} is [open] {name}[, featuring an open design].",
                                       "[open] {name} is located in the {direction} of {module}, occupying {dimension}[, featuring an open design].",
                                       "Inside {module}, there is [open] {name} to the {direction}, measuring {dimension}mm[, featuring an open design].",
                                       "The area in the {direction} of {module} ({dimension}) is [open] {name}[, featuring an open design]."]

room_unit_corner_template = ["{unit} has an [open] {name} measuring {length} by {width} in its {corner} corner[, featuring an open design].",
                             "In {unit}, there's [open] {name} in the {corner} corner sizing {length} long and {width} wide[, featuring an open design].",
                             "The [open] {name} is located in the {corner} corner of {unit}, with dimensions of {length}mm in length and {width}mm in width[, featuring an open design].",
                             "In {unit}'s internal {corner} corner, there is [open] {name} with a size of {length} * {width}[, featuring an open design].",
                             "The {corner} corner of {unit} contains [open] {name} with {length} mm and {width}[, featuring an open design]."]
room_unit_corner_offset_template = ["{unit} has an [open] {name} measuring {length} by {width} {offset} {offset_direction} starting from its {corner} corner[, featuring an open design].",                             
                                    "In {unit}, there's [open] {name} positioned {offset}mm {offset_direction}ward from the {corner} corner sizing {length} long and {width} wide[, featuring an open design].",                             
                                    "The [open] {name} is located {offset} {offset_direction} from the {corner} corner of {unit}, with dimensions of {length}mm in length and {width}mm in width[, featuring an open design].",                             
                                    "In {unit}'s internal {corner} corner, there is [open] {name} with a size of {length} * {width}[, featuring an open design], {offset} to {offset_direction} from the corner.",                             
                                    "The {corner} corner of {unit} contains [open] {name} with {length} mm and {width}[, featuring an open design], shifted {offset}mm {offset_direction}."]
room_module_unit_corner_template = ["{module} has an [open] {name} measuring {length} by {width} in its {corner} corner[, featuring an open design].",
                                    "In {module}, there's [open] {name} in the {corner} corner sizing {length} long and {width} wide[, featuring an open design].",
                                    "The [open] {name} is located in the {corner} corner of {module}, with dimensions of {length}mm in length and {width}mm in width[, featuring an open design].",
                                    "In {module}'s internal {corner} corner, there is [open] {name} with a size of {length} * {width}[, featuring an open design].",
                                    "The {corner} corner of {module} contains [open] {name} with {length} mm and {width}[, featuring an open design]."]
room_module_unit_corner_offset_template = ["{module} has an [open] {name} measuring {length} by {width} {offset} {offset_direction} starting from its {corner} corner[, featuring an open design].",                             
                                           "In {module}, there's [open] {name} positioned {offset}mm {offset_direction}ward from the {corner} corner sizing {length} long and {width} wide[, featuring an open design].",                             
                                           "The [open] {name} is located {offset} {offset_direction} from the {corner} corner of {module}, with dimensions of {length}mm in length and {width}mm in width[, featuring an open design].",                             
                                           "In {module}'s internal {corner} corner, there is [open] {name} with a size of {length} * {width}[, featuring an open design], {offset} to {offset_direction} from the corner.",                             
                                           "The {corner} corner of {module} contains [open] {name} with {length} mm and {width}[, featuring an open design], shifted {offset}mm {offset_direction}."]

room_relative_default_template = ["[open] {name} is located to the {direction} of {room}, with a length of {length}mm and a width of {width}mm[, featuring an open design].",
                                 "[open] {name} sits on {room}'s {direction} side, with dimensions of {length} * {width}[, featuring an open design].",
                                 "[open] {name} is {length}mm long and {width}mm wide, located to the {direction} of {room}[, featuring an open design].",
                                 "[open] {name} is to the {direction} of {room}, {length}mm by {width}mm[, featuring an open design].",
                                 "[open] {name} is positioned {direction} of {room}, measuring {length} in length and {width} in width[, featuring an open design]."]
room_relative_alignment_template = ["[open] {name} is positioned {direction} of {room} and aligned at the {alignment}, measuring {length} in length and {width} in width[, featuring an open design].",
                                    "[open] {name} ({length}mm * {width}mm) is {direction} of {room} and lined up at the {alignment} end[, featuring an open design].",
                                    "[open] {name} is aligned to the {alignment} on {room}'s {direction} side, measuring {length} in length and {width} in width[, featuring an open design].",
                                    "[open] {name}, measuring {length} by {width}, is situated {direction} of {room} against {alignment}[, featuring an open design].",
                                    "To the {direction} of {room} leaning to the {alignment}, there is [open] {name} sizing {length}mm by {width}mm[, featuring an open design]."]
room_relative_offset_template = ["[open] {name} is {length} mm long and {width} mm wide and sits {offset} mm {offset_direction} of the {alignment}ern side of {room}, to the {direction}[, featuring an open design].",
                                  "[open] {name} is located to the {direction} of {room}, measuring {length} in length and {width} in width, positioned {offset}mm {offset_direction}ward from {room}'s {alignment} edge[, featuring an open design].",
                                  "[open] {name} is {direction} of {room}, {offset} {offset_direction} from {alignment} edge, {length}*{width}[, featuring an open design].",
                                  "[open] {name} (measuring {length} by {width}) sits on the {direction} side of {room}, starting {offset}mm {offset_direction}ward from the {alignment} side[, featuring an open design].",
                                  "To the {direction} of {room}, there is [open] {name} sizing {length}mm by {width}mm, {offset}mm {offset_direction} of the {alignment}ern edge[, featuring an open design]."]

merge_modules_template = ["{modules} are merged.",
                          "{modules} together form a single space.",
                          "Combine {modules}.",
                          "The {modules}, are combined.",
                          "Merge {modules} into one unit."]
split_module_template = ["In the {direction} direction, {module} is {ratio} divided into two modules.",
                         "{module} is {ratio} split into two independent spatial modules along the {direction} axis.",
                         "{module} is divided into two parts {ratio} {direction}.",
                         "{module} is divided according to a {ratio} ratio along its {direction}.",
                         "Split {module} by {direction} in a {ratio} portion."]

door_inset_frontend = ["{set_dimension} recessed door",
                       "{set_dimension}mm indented door",
                       "{set_dimension} mm inset door",
                       "{set_dimension}mm embedded door",
                       "{set_dimension} mm recessed door"]
door_inset_backend = [", including a {set_dimension}mm wall recess.",
                      ", and the door is indented {set_dimension} along with the wall.",
                      ", with the door frame inset by {set_dimension} mm.",
                      ", recessed by {set_dimension} mm.",
                      ", {set_dimension} positioned in an inset wall."]
door_outward_fronted = ["{set_dimension}mm protruding door",
                        "{set_dimension}mm projecting door",
                        "{set_dimension}mm extended door",
                        "{set_dimension} mm outward door",
                        "{set_dimension} extended door"]
door_outward_backend = [", including a {set_dimension}mm wall projection.",     
                        ", and the door is jutted {set_dimension} along with the wall.",                      
                        ", with the door frame extended by {set_dimension} mm.",                      
                        ", outward by {set_dimension} mm.",                      
                        ", sticking out by {set_dimension}."]

create_door_for_module_default_template = ["The door of {module} is located on the {alignment} side of the {direction} wall.",
                                           "{module}'s door is on the {direction}ern wall near the {alignment}.",
                                           "A door is set at the {alignment} end of {module}'s {direction} wall.",
                                           "{module}'s door is positioned along the {direction} wall, positioned toward the {alignment}.",
                                           "The {module} door is situated on the {alignment} part of the {direction} wall."]
create_door_for_module_offset_template = ["{module}'s door is positioned on the {direction} wall, {offset}mm from the {alignment} wall.",
                                          "The door of {module} is located {offset} mm from the {alignment}ern end on the {direction}ern wall.",
                                          "The entrance door is on the {direction} wall of {module}, {offset} away from the {alignment}ern edge.",
                                          "Place a door {offset} from the {alignment} side of the {direction}ern wall of the {module}.",
                                          "{module} has a door at {offset}mm from the {alignment} on its {direction} wall."]

create_door_for_room_default_template = ["The door of {room} is located on the {alignment} side of the {direction} wall.",
                                         "{room}'s door is on the {direction}ern wall near the {alignment}.",
                                         "A door is set at the {alignment} end of {room}'s {direction} wall.",
                                         "{room}'s door is positioned along the {direction} wall, positioned toward the {alignment}.",
                                         "The {room} door is situated on the {alignment} part of the {direction} wall."]
create_door_for_room_offset_template = ["{room}'s door is positioned on the {direction} wall, {offset}mm from the {alignment} wall.",
                                        "The door of {room} is located {offset} mm from the {alignment}ern end on the {direction}ern wall.",
                                        "The entrance door is on the {direction} wall of {room}, {offset} away from the {alignment}ern edge.",
                                        "Place a door {offset} from the {alignment} side of the {direction}ern wall of the {room}.",
                                        "{room} has a door at {offset}mm from the {alignment} on its {direction} wall."]

create_door_for_mid_module_template = ["{module}'s door is in the middle of the {direction}ern wall.",
                                       "A door is located in the center of the {module}'s {direction} wall.",
                                       "{module} has a door right in the middle of the {direction} side.",
                                       "A door is positioned at the midpoint of the {direction} wall of {module}.",
                                       "A door sits in the middle of the {direction} wall of {module}."]
create_door_for_mid_room_template = ["{room}'s door is in the middle of the {direction}ern wall.",
                                     "A door is located in the center of the {room}'s {direction} wall.",
                                     "{room} has a door right in the middle of the {direction} side.",
                                     "A door is positioned at the midpoint of the {direction} wall of {room}.",
                                     "A door sits in the middle of the {direction} wall of {room}."]

create_hole_default_template = ["There is a {dimension}mm passage on the {alignment} side of the {direction} wall of {module}.",
                                "An opening is positioned on the {direction} edge of {module} against {alignment}, with a wide of {dimension}.",
                                "{module} has a {dimension} mm wide passageway located near the {alignment}ern part of the {direction} wall.",
                                "{module}'s {direction}ern wall features a {dimension}-wide hole at its {alignment}ern end.",
                                "On the {alignment} side of the {module}'s {direction} wall, there is a {dimension} mm passage hole."]
create_hole_offset_template = ["On the {direction} wall of {module}, there is a {dimension}mm passageway at a position {offset}mm from the {alignment}ern side.",
                               "{module} features a {dimension}mm-wide passage opening in the {direction} wall, placed {offset}mm from the {alignment} edge.",
                               "There is a hole on the {direction} wall of {module}, {offset} from the {alignment} wall, with a dimension of {dimension}.",
                               "A {dimension}-wide opening is removed on {module}'s {direction} wall starting {offset} from the {alignment}.",
                               "{module} has a hole opening of {dimension}mm located {offset}mm from the {alignment} along its {direction} wall."]

# safe execute the function
def safe_execute(func, *args, **kwargs):
    try:
        return func(*args, **kwargs)
    except Exception:
        return None

# parse the parameters into dictionary
def parse_parametes(params_str):
    params = {}
    splits = params_str.split(':')[1:]

    key_old = "document"
    for ss in splits[:-1]:
        value_old, key_new = ss.rsplit(',', 1)
        value_old = value_old.strip()
        key_new = key_new.strip()
        if value_old.startswith('"') and value_old.endswith('"'):
            value_old = value_old[1:-1]
        params[key_old] = value_old
        key_old = key_new
    
    value = splits[-1].strip()
    if value.startswith('"') and value.endswith('"'):
        value = value[1:-1]
    params[key_old] = value

    if "document" in params:
        del params["document"]

    return params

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
            "parameters": parse_parametes(params_str)
        }
        return result
    
    function_match = function_pattern.match(code)
    if function_match:
        class_name = function_match.group(1)
        function_name = function_match.group(2)
        params_str = function_match.group(3)
        result = {
            "function": function_name,
            "parameters": parse_parametes(params_str)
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
            "parameters": parse_parametes(params_str)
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
    # return None

# get the values of the code, as the code is a dictionary
def get_code_values(d):
    result = []
    for i in range(1, len(d) + 1):
        result.append(d[str(i)])
    return result

# compare two lists
def compare_list(lst_1, lst_2):
    if len(lst_1) != len(lst_2):
        return False
    for item in lst_1:
        if item not in lst_2:
            return False
    return True

# convert the string to snake case
def str2snake(s):
    return s.replace(" ", "_").lower()

# format the string, as some names are in snake case
def snake2str(s):
    parts = s.split('_')
    formatted = ' '.join(part.capitalize() for part in parts)
    return formatted

# get random name for module and room and vanilla unit
def get_random_name(name):
    snake = str2snake(name)
    lower_case = name.lower()
    return random.choice([name, snake, lower_case])

# get random name for unit
def get_random_name_for_unit(name):
    snake = str2snake(name)
    lower_case = name.lower()
    if "Unit" not in name:
        return random.choice([name, snake, lower_case])     
    dwelling_name = name.replace("Unit", "Dwelling")
    snake_dwelling = str2snake(dwelling_name)
    lower_case_dwelling = dwelling_name.lower()
    flat_name = name.replace("Unit", "Flat")
    snake_flat = str2snake(flat_name)
    lower_case_flat = flat_name.lower()
    return random.choice([name, snake, lower_case, dwelling_name, snake_dwelling, lower_case_dwelling, flat_name, snake_flat, lower_case_flat])

# get random direction name for split
def get_random_split_direction(direction):
    if direction == "north-south":
        return random.choice(["north-south", "south-north", "length"])
    if direction == "west-east":
        return random.choice(["west-east", "east-west", "width"])

# get random open option
def get_random_open(text, open):
    if open == "false":
        return text.replace("[open] ", "").replace("[, featuring an open design]", "")
    else:
        ran = random.randint(0, 1)
        if ran == 0:
            text = text.replace("[open]", "open")
            text = text.replace("[, featuring an open design]", "")
        else:
            text = text.replace("[open] ", "")
            text = text.replace("[, featuring an open design]", ", featuring an open design")
        return text

# get random ratio description
def get_random_ratio(ratio):
    if ratio == "0.5":
        return random.choice(["half", "0.5:0.5", "averagely", "evenly"])
    else:
        return ratio + ":" + str(1 - float(ratio))

# get random door set
def get_random_door_set(text, set, set_dimension):
    if set == "none":
        return text

    if set == "in":
        fronted = random.choice(door_inset_frontend).format(set_dimension=set_dimension)
        backend = random.choice(door_inset_backend).format(set_dimension=set_dimension)
    elif set == "out":
        fronted = random.choice(door_outward_fronted).format(set_dimension=set_dimension)
        backend = random.choice(door_outward_backend).format(set_dimension=set_dimension)
    else:
        raise ValueError("Invalid set value for door in parsing")
    
    ran = random.randint(0, 1)
    if ran == 0: # fronted
        text = text.replace("door", fronted)
    else: # backend
        text = text[:-1] + backend
    return text

# extract the list from the string, e.g. {a, b, c} to [a, b, c]
def extract_list_from_str(text):
    matches = re.findall(r'\{([^}]+)', text)
    if matches:
        extraction = [ext.strip() for ext in matches[0].split(',')]
    return extraction

# convert list to string, e.g. [a, b, c] to 'a, b, c'
def convert_list_to_str(lst, no_space=False):
    if no_space:
        lst_1 = [snake2str(e) for e in lst]
        str_1 = ", ".join(lst_1)
        return str_1
    lst_1 = [snake2str(e) for e in lst]
    lst_2 = [e.split(' ')[1].strip() if i > 0 else e for i, e in enumerate(lst_1)]
    str_1 = ", ".join(lst_1)
    str_2 = ", ".join(lst_2)
    return random.choice([str_1, str_2])

# fulfill the template for new module
def fulfill_for_new_module(parsed):
    parameters = parsed["parameters"]
    param_keys = list(parameters.keys())
    name = get_random_name(parameters["name"])
    length = parameters["length"]
    width = parameters["width"]
    
    if compare_list(param_keys, module_absolute):
        return random.choice(module_absolute_template).format(name=name, length=length, width=width)
    
    if compare_list(param_keys, module_relative):
        module = get_random_name(snake2str(parameters["module"]))
        direction = parameters["direction"]
        alignment = parameters["alignment"]
        offset_direction = parameters["offset_direction"]
        offset = parameters["offset"]
        if alignment == "none":
            return random.choice(module_relative_default_template).format(name=name, module=module, direction=direction, length=length, width=width)
        if offset_direction == "none":
            return random.choice(module_relative_alignment_template).format(name=name, module=module, direction=direction, length=length, width=width, alignment=alignment)
        return random.choice(module_relative_offset_template).format(name=name, module=module, direction=direction, length=length, width=width, alignment=alignment, offset_direction=offset_direction, offset=offset)

    raise ValueError("Invalid parameters for new module in parsing")

# fulfill the template for new unit
def fulfill_for_new_unit(parsed):
    parameters = parsed["parameters"]
    param_keys = list(parameters.keys())
    name = get_random_name_for_unit(parameters["name"])
    modules = parameters["modules"]
    modules = extract_list_from_str(modules)
    modules = convert_list_to_str(modules)
    
    if compare_list(param_keys, unit_modules):
        return random.choice(unit_modules_template).format(name=name, modules=modules)
    if compare_list(param_keys, unit_modules_direction):
        direction = parameters["direction"]
        dimensions = parameters["dimensions"]
        dimensions = extract_list_from_str(dimensions)
        dimensions = convert_list_to_str(dimensions, no_space=True)
        return random.choice(unit_modules_direction_template).format(name=name, direction=direction, dimensions=dimensions, modules=modules)
    raise ValueError("Invalid parameters for new unit in parsing")

# fulfill the template for new room
def fulfill_for_new_room(parsed):
    parameters = parsed["parameters"]
    param_keys = list(parameters.keys())
    name = get_random_name(parameters["name"])
    unit = get_random_name(snake2str(parameters["unit"]))

    if compare_list(param_keys, room_unit):
        if parameters["regular"] == "true":
            return random.choice(room_unit_template).format(unit=unit, name=name)
        return random.choice(room_unit_noregular_template).format(unit=unit, name=name)
    if compare_list(param_keys, room_module_unit):
        module = get_random_name(snake2str(parameters["module"]))
        if parameters["regular"] == "true":
            return random.choice(room_module_unit_template).format(module=module, name=name)
        return random.choice(room_module_unit_noregular_template).format(module=module, name=name)       

    if compare_list(param_keys, room_unit_direction):
        direction = parameters["direction"]
        dimension = parameters["dimension"]
        open = parameters["open"]
        text = random.choice(room_unit_direction_template).format(unit=unit, direction=direction, dimension=dimension, name=name)
        text = get_random_open(text, open)
        return text
    if compare_list(param_keys, room_module_unit_direction):
        try:
            module = get_random_name(snake2str(parameters["module"]))
            direction = parameters["direction"]
            dimension = parameters["dimension"]
            open = parameters["open"]
            text = random.choice(room_module_unit_direction_template).format(module=module, direction=direction, dimension=dimension, name=name)
            text = get_random_open(text, open)
        except:
            print(text)
        return text

    if compare_list(param_keys, room_unit_corner):
        corner = parameters["corner"]
        length = parameters["length"]
        width = parameters["width"]
        open = parameters["open"]
        offset_direction = parameters["offset_direction"]
        offset = parameters["offset"]
        if offset_direction == "none":
            text = random.choice(room_unit_corner_template).format(unit=unit, corner=corner, name=name, length=length, width=width)
        else:
            text = random.choice(room_unit_corner_offset_template).format(unit=unit, corner=corner, name=name, length=length, width=width, offset_direction=offset_direction, offset=offset)
        text = get_random_open(text, open)
        return text
    if compare_list(param_keys, room_module_unit_corner):
        module = get_random_name(snake2str(parameters["module"]))
        corner = parameters["corner"]
        length = parameters["length"]
        width = parameters["width"]
        open = parameters["open"]
        offset_direction = parameters["offset_direction"]
        offset = parameters["offset"]
        if offset_direction == "none":
            text = random.choice(room_module_unit_corner_template).format(module=module, corner=corner, name=name, length=length, width=width)
        else:
            text = random.choice(room_module_unit_corner_offset_template).format(module=module, corner=corner, name=name, length=length, width=width, offset_direction=offset_direction, offset=offset)
        text = get_random_open(text, open)
        return text
    
    if compare_list(param_keys, room_relative):
        room = get_random_name(snake2str(parameters["room"]))
        direction = parameters["direction"]
        length = parameters["length"]
        width = parameters["width"]
        open = parameters["open"]
        alignment = parameters["alignment"]
        offset_direction = parameters["offset_direction"]
        offset = parameters["offset"]
        if alignment == "none":
            text = random.choice(room_relative_default_template).format(name=name, room=room, direction=direction, length=length, width=width)
        elif offset_direction == "none":
            text = random.choice(room_relative_alignment_template).format(name=name, room=room, direction=direction, length=length, width=width, alignment=alignment)
        else:
            text = random.choice(room_relative_offset_template).format(name=name, room=room, direction=direction, length=length, width=width, alignment=alignment, offset_direction=offset_direction, offset=offset)
        text = get_random_open(text, open)
        return text

    raise ValueError("Invalid parameters for new room in parsing")

# fulfill the template for merge modules
def fulfill_for_merge(parsed):
    parameters = parsed["parameters"]
    param_keys = list(parameters.keys())
    modules = parameters["modules"]
    modules = extract_list_from_str(modules)
    modules = convert_list_to_str(modules)
    
    if compare_list(param_keys, merge_modules):
        return random.choice(merge_modules_template).format(modules=modules)
    
    raise ValueError("Invalid parameters for merge in parsing")

# fulfill the template for split module
def fulfill_for_split(parsed):
    parameters = parsed["parameters"]
    param_keys = list(parameters.keys())
    module = get_random_name(snake2str(parameters["module"]))
    direction = parameters["direction"]
    direction = get_random_split_direction(direction)
    ratio = parameters["ratio"]
    ratio = get_random_ratio(ratio)
    
    if compare_list(param_keys, split_module):
        return random.choice(split_module_template).format(module=module, direction=direction, ratio=ratio)
    
    raise ValueError("Invalid parameters for split in parsing")

# fulfill the template for door
def fulfill_for_door(parsed):
    parameters = parsed["parameters"]
    param_keys = list(parameters.keys())
    direction = parameters["direction"]
    set = parameters["set"]
    set_dimension = parameters["set_dimension"]
    
    if compare_list(param_keys, create_door_for_module):
        module = get_random_name(snake2str(parameters["module"]))
        alignment = parameters["alignment"]
        offset = parameters["offset"]
        if offset == "0":
            text = random.choice(create_door_for_module_default_template).format(module=module, direction=direction, alignment=alignment)
        else:
            text = random.choice(create_door_for_module_offset_template).format(module=module, direction=direction, alignment=alignment, offset=offset)
        text = get_random_door_set(text, set, set_dimension)
        return text
    
    if compare_list(param_keys, create_door_for_room):
        room = get_random_name(snake2str(parameters["room"]))
        alignment = parameters["alignment"]
        offset = parameters["offset"]
        if offset == "0":
            text = random.choice(create_door_for_room_default_template).format(room=room, direction=direction, alignment=alignment)
        else:
            text = random.choice(create_door_for_room_offset_template).format(room=room, direction=direction, alignment=alignment, offset=offset)
        text = get_random_door_set(text, set, set_dimension)
        return text
    
    if compare_list(param_keys, create_door_for_mid_module):
        module = get_random_name(snake2str(parameters["module"]))
        text = random.choice(create_door_for_mid_module_template).format(module=module, direction=direction)
        text = get_random_door_set(text, set, set_dimension)
        return text
    
    if compare_list(param_keys, create_door_for_mid_room):
        room = get_random_name(snake2str(parameters["room"]))
        text = random.choice(create_door_for_mid_room_template).format(room=room, direction=direction)
        text = get_random_door_set(text, set, set_dimension)
        return text

    raise ValueError("Invalid parameters for door in parsing")

# fulfill the template for hole
def fulfill_for_hole(parsed):
    parameters = parsed["parameters"]
    param_keys = list(parameters.keys())
    module = get_random_name(snake2str(parameters["module"]))
    direction = parameters["direction"]
    alignment = parameters["alignment"]
    offset = parameters["offset"]
    dimension = parameters["dimension"]

    if compare_list(param_keys, create_hole):
        if offset == "0":
            text = random.choice(create_hole_default_template).format(module=module, direction=direction, alignment=alignment, dimension=dimension)
        else:
            text = random.choice(create_hole_offset_template).format(module=module, direction=direction, alignment=alignment, offset=offset, dimension=dimension)
        return text
    
    raise ValueError("Invalid parameters for hole in parsing")

# template of natural language description
def fulfill_template(parsed):
    if parsed["function"] == "new Module":
        return fulfill_for_new_module(parsed)
    if parsed["function"] == "new Unit":
        return fulfill_for_new_unit(parsed)
    if parsed["function"] == "new Room":
        return fulfill_for_new_room(parsed)
    if parsed["function"] == "MergeModules":
        return fulfill_for_merge(parsed)
    if parsed["function"] == "SplitModule":
        return fulfill_for_split(parsed)
    if "CreateDoor" in parsed["function"]:
        return fulfill_for_door(parsed)
    if parsed["function"] == "CreateHole":
        return fulfill_for_hole(parsed)
    if parsed["function"] == "assignment":
        return None
    raise ValueError("Invalid function in parsing")

# convert the code to natural language description
def convert_code_to_language(code):
    code = get_code_values(code)
    all_results = {}
    for i, line in enumerate(code):
        parsed = parse_csharp_line(line)
        if parsed is None:
            continue
        result = fulfill_template(parsed)
        if result is None:
            continue
        all_results[str(i+1)] = result
    return all_results

def main():
    origin_path = "../data/final_w_document/all_origin_data.json"
    partially_synthetic_path = "../data/final_w_document/partially_synthetic_data.json"

    with open(origin_path, "r", encoding="utf-8") as f:
        all_data = json.load(f)

    synthetic_data = []
    for data in all_data:
        idx = data["id"]
        code = data["code"]

        random.seed(1)
        description_1 = convert_code_to_language(code)
        random.seed(2)
        description_2 = convert_code_to_language(code)
        random.seed(3)
        description_3 = convert_code_to_language(code)
        random.seed(4)
        description_4 = convert_code_to_language(code)
        random.seed(5)
        description_5 = convert_code_to_language(code)
        random.seed(6)
        description_6 = convert_code_to_language(code)
        random.seed(7)
        description_7 = convert_code_to_language(code)
        random.seed(8)
        description_8 = convert_code_to_language(code)
        random.seed(9)
        description_9 = convert_code_to_language(code)
        random.seed(10)
        description_10 = convert_code_to_language(code)

        new_data = {"id": idx,
                    "description_1": description_1,
                    "description_2": description_2,
                    "description_3": description_3,
                    "description_4": description_4,
                    "description_5": description_5,
                    "description_6": description_6,
                    "description_7": description_7,
                    "description_8": description_8,
                    "description_9": description_9,
                    "description_10": description_10,
                    "code": code}
        synthetic_data.append(new_data)

    with open(partially_synthetic_path, "w", encoding="utf-8") as f:
        json.dump(synthetic_data, f, indent=4, ensure_ascii=False)

    print("Partially synthetic data has been generated successfully!")

if __name__ == "__main__":
    main()
