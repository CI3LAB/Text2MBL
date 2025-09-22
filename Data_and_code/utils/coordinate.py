import json
import os
import re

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
def parse_parametes(params_str):
    params = {}
    splits = params_str.split(':')

    key_old = splits[0].strip()
    for ss in splits[1:-1]:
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

# format the string, as some names are in snake case
def format_string(s):
    parts = s.split('_')
    formatted = ' '.join(part.capitalize() for part in parts)
    return formatted

# get the location information given the object
def get_location_given_obj(obj, locations):
    for location in locations:
        if location["object"] == obj:
            return location
    # print(obj)
    raise ValueError("Object not found in locations")

# compare two lists
def compare_list(lst_1, lst_2):
    if len(lst_1) != len(lst_2):
        return False
    for item in lst_1:
        if item not in lst_2:
            return False
    return True

# get the location of the module described in the code line
def get_module_location(parsed_line, modules_locations):
    param_keys = list(parsed_line["parameters"].keys())
    if not compare_list(param_keys, module_relative):
        raise ValueError("Invalid C# code format for new Module")

    object_module = parsed_line["object"]
    anchor = parsed_line["parameters"]["module"]
    anchor_location = get_location_given_obj(anchor, modules_locations)

    name = parsed_line["parameters"]["name"]
    direction = parsed_line["parameters"]["direction"]
    length = float(parsed_line["parameters"]["length"])
    width = float(parsed_line["parameters"]["width"])
    alignment = parsed_line["parameters"]["alignment"]
    offset_direction = parsed_line["parameters"]["offset_direction"]
    offset = float(parsed_line["parameters"]["offset"])

    if offset_direction == "south" or offset_direction == "west":
        offset = -offset

    if direction == "north":
        if alignment == "west" or alignment == "none":
            left_bottom_x = anchor_location["left_bottom_x"] + offset
        else:
            left_bottom_x = anchor_location["left_bottom_x"] + anchor_location["length"] - length + offset
        left_bottom_y = anchor_location["left_bottom_y"] + anchor_location["width"]

    elif direction == "south":
        if alignment == "west" or alignment == "none":
            left_bottom_x = anchor_location["left_bottom_x"] + offset
        else:
            left_bottom_x = anchor_location["left_bottom_x"] + anchor_location["length"] - length + offset
        left_bottom_y = anchor_location["left_bottom_y"] - width

    elif direction == "west":
        if alignment == "south" or alignment == "none":
            left_bottom_y = anchor_location["left_bottom_y"] + offset
        else:
            left_bottom_y = anchor_location["left_bottom_y"] + anchor_location["width"] - width + offset
        left_bottom_x = anchor_location["left_bottom_x"] - length

    elif direction == "east":
        if alignment == "south" or alignment == "none":
            left_bottom_y = anchor_location["left_bottom_y"] + offset
        else:
            left_bottom_y = anchor_location["left_bottom_y"] + anchor_location["width"] - width + offset
        left_bottom_x = anchor_location["left_bottom_x"] + anchor_location["length"]

    else:
        raise ValueError("Invalid direction in module location")

    return {
        "object": object_module,
        "left_bottom_x": left_bottom_x,
        "left_bottom_y": left_bottom_y,
        "name": name,
        "length": length,
        "width": width
    }

# get the location of the module described in the code line invoked by SplitModule
def get_split_module_location(parsed_line, modules_locations):
    param_keys = list(parsed_line["parameters"].keys())
    if not compare_list(param_keys, split_module):
        raise ValueError("Invalid C# code format for SplitModule")

    anchor = parsed_line["parameters"]["module"]
    anchor_location = get_location_given_obj(anchor, modules_locations)

    direction = parsed_line["parameters"]["direction"]
    ratio = float(parsed_line["parameters"]["ratio"])

    if direction == "north-south":
        object_module_1 = f"{anchor}_west"
        object_module_2 = f"{anchor}_east"
        length_1 = anchor_location["length"] * ratio
        length_2 = anchor_location["length"] * (1 - ratio)
        width_1 = anchor_location["width"]
        width_2 = anchor_location["width"]
        left_bottom_x_1 = anchor_location["left_bottom_x"]
        left_bottom_x_2 = anchor_location["left_bottom_x"] + length_1
        left_bottom_y_1 = anchor_location["left_bottom_y"]
        left_bottom_y_2 = anchor_location["left_bottom_y"]   
    elif direction == "west-east":
        object_module_1 = f"{anchor}_north"
        object_module_2 = f"{anchor}_south"
        length_1 = anchor_location["length"]
        length_2 = anchor_location["length"]
        width_1 = anchor_location["width"] * ratio
        width_2 = anchor_location["width"] * (1 - ratio)
        left_bottom_x_1 = anchor_location["left_bottom_x"]
        left_bottom_x_2 = anchor_location["left_bottom_x"]
        left_bottom_y_1 = anchor_location["left_bottom_y"] + anchor_location["width"] - width_1
        left_bottom_y_2 = anchor_location["left_bottom_y"]
    else:
        raise ValueError("Invalid direction in module location during split")
    
    return (
        {
            "object": object_module_1,
            "left_bottom_x": left_bottom_x_1,
            "left_bottom_y": left_bottom_y_1,
            "name": format_string(object_module_1),
            "length": length_1,
            "width": width_1
        },
        {
            "object": object_module_2,
            "left_bottom_x": left_bottom_x_2,
            "left_bottom_y": left_bottom_y_2,
            "name": format_string(object_module_2),
            "length": length_2,
            "width": width_2
        }
    )

# extract the module coordinates from the code
def module_coordinate_extraction(code):
    modules_locations = []

    code = get_code_values(code)

    line_0 = code[0]
    parsed_line_0 = parse_csharp_line(line_0)
    if parsed_line_0["function"] != "new Module":
        raise ValueError("Invalid C# code format for new Module")
    modules_locations.append(
        {
            "object": parsed_line_0["object"],
            "left_bottom_x": 0,
            "left_bottom_y": 0,
            "name": parsed_line_0["parameters"]["name"],
            "length": float(parsed_line_0["parameters"]["length"]),
            "width": float(parsed_line_0["parameters"]["width"]),
        }
    )

    for line in code[1:]:
        parsed_line = parse_csharp_line(line)
        # extract module coordinate
        if parsed_line["function"] == "new Module":
            location = safe_execute(get_module_location, parsed_line, modules_locations)
            if location:
                modules_locations.append(location)
        if parsed_line["function"] == "SplitModule":
            module_split_1, module_split_2 = safe_execute(get_split_module_location, parsed_line, modules_locations)
            if module_split_1 and module_split_2:
                modules_locations.append(module_split_1)
                modules_locations.append(module_split_2)

    return modules_locations

# extract the module coordinates from the code (for positional argument)
def module_coordinate_extraction_for_positional(parsed_lines):
    modules_locations = []

    parsed_line_0 = parsed_lines[0]
    if parsed_line_0["function"] != "new Module":
        raise ValueError("Invalid C# code format for new Module")
    modules_locations.append(
        {
            "object": parsed_line_0["object"],
            "left_bottom_x": 0,
            "left_bottom_y": 0,
            "name": parsed_line_0["parameters"]["name"],
            "length": float(parsed_line_0["parameters"]["length"]),
            "width": float(parsed_line_0["parameters"]["width"]),
        }
    )

    for parsed_line in parsed_lines[1:]:
        # extract module coordinate
        if parsed_line["function"] == "new Module":
            location = safe_execute(get_module_location, parsed_line, modules_locations)
            if location:
                modules_locations.append(location)
        if parsed_line["function"] == "SplitModule":
            module_split_1, module_split_2 = safe_execute(get_split_module_location, parsed_line, modules_locations)
            if module_split_1 and module_split_2:
                modules_locations.append(module_split_1)
                modules_locations.append(module_split_2)

    return modules_locations

# extract the list from the string, e.g. {a, b, c} to [a, b, c]
def extract_list_from_str(text):
    matches = re.findall(r'\{([^}]+)', text)
    if matches:
        extraction = [ext.strip() for ext in matches[0].split(',')]
    return extraction

# get the location of the unit described in the code line
def get_unit_location(parsed_line, modules_locations):
    param_keys = list(parsed_line["parameters"].keys())
    if compare_list(param_keys, unit_modules):
        object_unit = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        modules = parsed_line["parameters"]["modules"]
        modules = extract_list_from_str(modules)
        all_left_bottom_x = []
        all_left_bottom_y = []
        all_right_top_x = []
        all_right_top_y = []
        for module in modules:
            location = get_location_given_obj(module, modules_locations)
            all_left_bottom_x.append(location["left_bottom_x"])
            all_left_bottom_y.append(location["left_bottom_y"])
            all_right_top_x.append(location["left_bottom_x"] + location["length"])
            all_right_top_y.append(location["left_bottom_y"] + location["width"])
        left_bottom_x = min(all_left_bottom_x)
        left_bottom_y = min(all_left_bottom_y)
        right_top_x = max(all_right_top_x)
        right_top_y = max(all_right_top_y)
        length = right_top_x - left_bottom_x
        width = right_top_y - left_bottom_y
        return {
            "object": object_unit,
            "left_bottom_x": left_bottom_x,
            "left_bottom_y": left_bottom_y,
            "name": name,
            "length": length,
            "width": width
        }
    elif compare_list(param_keys, unit_modules_direction):
        object_unit = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        direction = parsed_line["parameters"]["direction"]
        modules = parsed_line["parameters"]["modules"]
        dimensions = parsed_line["parameters"]["dimensions"]
        modules = extract_list_from_str(modules)
        dimensions = extract_list_from_str(dimensions)
        dimensions = [float(dimension) for dimension in dimensions]
        all_left_bottom_x = []
        all_left_bottom_y = []
        all_right_top_x = []
        all_right_top_y = []
        for module, dimension in zip(modules, dimensions):
            location = get_location_given_obj(module, modules_locations)
            if direction == "north":
                left_bottom_x = location["left_bottom_x"]
                left_bottom_y = location["left_bottom_y"] + location["width"] - dimension
                right_top_x = location["left_bottom_x"] + location["length"]
                right_top_y = location["left_bottom_y"] + location["width"]
            elif direction == "south":
                left_bottom_x = location["left_bottom_x"]
                left_bottom_y = location["left_bottom_y"]
                right_top_x = location["left_bottom_x"] + location["length"]
                right_top_y = location["left_bottom_y"] + dimension
            elif direction == "west":
                left_bottom_x = location["left_bottom_x"]
                left_bottom_y = location["left_bottom_y"]
                right_top_x = location["left_bottom_x"] + dimension
                right_top_y = location["left_bottom_y"] + location["width"]
            elif direction == "east":
                left_bottom_x = location["left_bottom_x"] + location["length"] - dimension
                left_bottom_y = location["left_bottom_y"]
                right_top_x = location["left_bottom_x"] + location["length"]
                right_top_y = location["left_bottom_y"] + location["width"]
            else:
                raise ValueError("Invalid direction in unit location")
            all_left_bottom_x.append(left_bottom_x)
            all_left_bottom_y.append(left_bottom_y)
            all_right_top_x.append(left_bottom_x + location["length"])
            all_right_top_y.append(left_bottom_y + location["width"])
        left_bottom_x = min(all_left_bottom_x)
        left_bottom_y = min(all_left_bottom_y)
        right_top_x = max(all_right_top_x)
        right_top_y = max(all_right_top_y)
        length = right_top_x - left_bottom_x
        width = right_top_y - left_bottom_y
        return {
            "object": object_unit,
            "left_bottom_x": left_bottom_x,
            "left_bottom_y": left_bottom_y,
            "name": name,
            "length": length,
            "width": width
        }
    else:
        raise ValueError("Invalid C# code format for new Unit")

# extract the unit coordinates from the code
def unit_coordinate_extraction(code, modules_locations):
    units_locations = []

    code = get_code_values(code)

    for line in code:
        parsed_line = parse_csharp_line(line)
        if parsed_line["function"] == "new Unit":
            location = safe_execute(get_unit_location, parsed_line, modules_locations)
            if location:
                units_locations.append(location)

    return units_locations

# extract the unit coordinates from the code (for positional argument)
def unit_coordinate_extraction_for_positional(parsed_lines, modules_locations):
    units_locations = []

    for parsed_line in parsed_lines:
        if parsed_line["function"] == "new Unit":
            location = safe_execute(get_unit_location, parsed_line, modules_locations)
            if location:
                units_locations.append(location)

    return units_locations

# get the location of the room described in the code line
def get_room_location(parsed_line, modules_locations, units_locations, rooms_locations):
    param_keys = list(parsed_line["parameters"].keys())
    if compare_list(param_keys, room_unit):
        object_room = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        unit = parsed_line["parameters"]["unit"]
        location = get_location_given_obj(unit, units_locations)
        return {
            "object": object_room,
            "left_bottom_x": location["left_bottom_x"],
            "left_bottom_y": location["left_bottom_y"],
            "name": name,
            "length": location["length"],
            "width": location["width"]
        }
    elif compare_list(param_keys, room_module_unit):
        object_room = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        module = parsed_line["parameters"]["module"]
        unit = parsed_line["parameters"]["unit"]
        location = get_location_given_obj(module, modules_locations)
        return {
            "object": object_room,
            "left_bottom_x": location["left_bottom_x"],
            "left_bottom_y": location["left_bottom_y"],
            "name": name,
            "length": location["length"],
            "width": location["width"]
        }
    elif compare_list(param_keys, room_unit_direction):
        object_room = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        unit = parsed_line["parameters"]["unit"]
        direction = parsed_line["parameters"]["direction"]
        dimension = float(parsed_line["parameters"]["dimension"])
        location = get_location_given_obj(unit, units_locations)
        if direction == "north":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"] + location["width"] - dimension
            length = location["length"]
            width = dimension
        elif direction == "south":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"]
            length = location["length"]
            width = dimension
        elif direction == "west":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"]
            length = dimension
            width = location["width"]
        elif direction == "east":
            left_bottom_x = location["left_bottom_x"] + location["length"] - dimension
            left_bottom_y = location["left_bottom_y"]
            length = dimension
            width = location["width"]
        else:
            raise ValueError("Invalid direction in room location")
        return {
            "object": object_room,
            "left_bottom_x": left_bottom_x,
            "left_bottom_y": left_bottom_y,
            "name": name,
            "length": length,
            "width": width
        }
    elif compare_list(param_keys, room_module_unit_direction):
        object_room = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        module = parsed_line["parameters"]["module"]
        unit = parsed_line["parameters"]["unit"]
        direction = parsed_line["parameters"]["direction"]
        dimension = float(parsed_line["parameters"]["dimension"])
        location = get_location_given_obj(module, modules_locations)
        if direction == "north":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"] + location["width"] - dimension
            length = location["length"]
            width = dimension
        elif direction == "south":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"]
            length = location["length"]
            width = dimension
        elif direction == "west":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"]
            length = dimension
            width = location["width"]
        elif direction == "east":
            left_bottom_x = location["left_bottom_x"] + location["length"] - dimension
            left_bottom_y = location["left_bottom_y"]
            length = dimension
            width = location["width"]
        else:
            raise ValueError("Invalid direction in room location")
        return {
            "object": object_room,
            "left_bottom_x": left_bottom_x,
            "left_bottom_y": left_bottom_y,
            "name": name,
            "length": length,
            "width": width
        }
    elif compare_list(param_keys, room_unit_corner):
        object_room = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        unit = parsed_line["parameters"]["unit"]
        corner = parsed_line["parameters"]["corner"]
        length = float(parsed_line["parameters"]["length"])
        width = float(parsed_line["parameters"]["width"])
        offset_direction = parsed_line["parameters"]["offset_direction"]
        offset = float(parsed_line["parameters"]["offset"])
        location = get_location_given_obj(unit, units_locations)
        if corner == "southeast":
            left_bottom_x = location["left_bottom_x"] + location["length"] - length
            left_bottom_y = location["left_bottom_y"]
            if offset_direction == "west":
                left_bottom_x -= offset
            if offset_direction == "north":
                left_bottom_y += offset
        elif corner == "southwest":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"]
            if offset_direction == "east":
                left_bottom_x += offset
            if offset_direction == "north":
                left_bottom_y += offset
        elif corner == "northwest":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"] + location["width"] - width
            if offset_direction == "east":
                left_bottom_x += offset
            if offset_direction == "south":
                left_bottom_y -= offset
        elif corner == "northeast":
            left_bottom_x = location["left_bottom_x"] + location["length"] - length
            left_bottom_y = location["left_bottom_y"] + location["width"] - width
            if offset_direction == "west":
                left_bottom_x -= offset
            if offset_direction == "south":
                left_bottom_y -= offset
        else:
            raise ValueError("Invalid corner in room location")
        return {
            "object": object_room,
            "left_bottom_x": left_bottom_x,
            "left_bottom_y": left_bottom_y,
            "name": name,
            "length": length,
            "width": width
        }
    elif compare_list(param_keys, room_module_unit_corner):
        object_room = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        module = parsed_line["parameters"]["module"]
        unit = parsed_line["parameters"]["unit"]
        corner = parsed_line["parameters"]["corner"]
        length = float(parsed_line["parameters"]["length"])
        width = float(parsed_line["parameters"]["width"])
        offset_direction = parsed_line["parameters"]["offset_direction"]
        offset = float(parsed_line["parameters"]["offset"])
        location = get_location_given_obj(module, modules_locations)
        if corner == "southeast":
            left_bottom_x = location["left_bottom_x"] + location["length"] - length
            left_bottom_y = location["left_bottom_y"]
            if offset_direction == "west":
                left_bottom_x -= offset
            if offset_direction == "north":
                left_bottom_y += offset
        elif corner == "southwest":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"]
            if offset_direction == "east":
                left_bottom_x += offset
            if offset_direction == "north":
                left_bottom_y += offset
        elif corner == "northwest":
            left_bottom_x = location["left_bottom_x"]
            left_bottom_y = location["left_bottom_y"] + location["width"] - width
            if offset_direction == "east":
                left_bottom_x += offset
            if offset_direction == "south":
                left_bottom_y -= offset
        elif corner == "northeast":
            left_bottom_x = location["left_bottom_x"] + location["length"] - length
            left_bottom_y = location["left_bottom_y"] + location["width"] - width
            if offset_direction == "west":
                left_bottom_x -= offset
            if offset_direction == "south":
                left_bottom_y -= offset
        else:
            raise ValueError("Invalid corner in room location")
        return {
            "object": object_room,
            "left_bottom_x": left_bottom_x,
            "left_bottom_y": left_bottom_y,
            "name": name,
            "length": length,
            "width": width
        }
    elif compare_list(param_keys, room_relative):
        object_room = parsed_line["object"]
        name = parsed_line["parameters"]["name"]
        unit = parsed_line["parameters"]["unit"]
        anchor_room = parsed_line["parameters"]["room"]
        direction = parsed_line["parameters"]["direction"]
        length = float(parsed_line["parameters"]["length"])
        width = float(parsed_line["parameters"]["width"])
        alignment = parsed_line["parameters"]["alignment"]
        offset_direction = parsed_line["parameters"]["offset_direction"]
        offset = float(parsed_line["parameters"]["offset"])

        anchor_location = get_location_given_obj(anchor_room, rooms_locations)

        if offset_direction == "south" or offset_direction == "west":
            offset = -offset
        
        if direction == "north":
            if alignment == "west" or alignment == "none":
                left_bottom_x = anchor_location["left_bottom_x"] + offset
            else:
                left_bottom_x = anchor_location["left_bottom_x"] + anchor_location["length"] - length + offset
            left_bottom_y = anchor_location["left_bottom_y"] + anchor_location["width"]
        
        elif direction == "south":
            if alignment == "west" or alignment == "none":
                left_bottom_x = anchor_location["left_bottom_x"] + offset
            else:
                left_bottom_x = anchor_location["left_bottom_x"] + anchor_location["length"] - length + offset
            left_bottom_y = anchor_location["left_bottom_y"] - width
        
        elif direction == "west":
            if alignment == "south" or alignment == "none":
                left_bottom_y = anchor_location["left_bottom_y"] + offset
            else:
                left_bottom_y = anchor_location["left_bottom_y"] + anchor_location["width"] - width + offset
            left_bottom_x = anchor_location["left_bottom_x"] - length
        
        elif direction == "east":
            if alignment == "south" or alignment == "none":
                left_bottom_y = anchor_location["left_bottom_y"] + offset
            else:
                left_bottom_y = anchor_location["left_bottom_y"] + anchor_location["width"] - width + offset
            left_bottom_x = anchor_location["left_bottom_x"] + anchor_location["length"]
        
        else:
            raise ValueError("Invalid direction in module location")

        return {
            "object": object_room,
            "left_bottom_x": left_bottom_x,
            "left_bottom_y": left_bottom_y,
            "name": name,
            "length": length,
            "width": width
        }

    else:
        raise ValueError("Invalid C# code format for new Room")

# extract the room coordinates from the code
def room_coordinate_extraction(code, modules_locations, units_locations):
    rooms_locations = []

    code = get_code_values(code)

    for line in code:
        parsed_line = parse_csharp_line(line)
        if parsed_line["function"] == "new Room":
            location = safe_execute(get_room_location, parsed_line, modules_locations, units_locations, rooms_locations)
            if location:
                rooms_locations.append(location)

    return rooms_locations

# extract the room coordinates from the code (for positional argument)
def room_coordinate_extraction_for_positional(parsed_lines, modules_locations, units_locations):
    rooms_locations = []

    for parsed_line in parsed_lines:
        if parsed_line["function"] == "new Room":
            location = safe_execute(get_room_location, parsed_line, modules_locations, units_locations, rooms_locations)
            if location:
                rooms_locations.append(location)

    return rooms_locations

def main():
    with open("../data/final/all_origin_data.json", "r", encoding="utf-8") as f:
        origin_data = json.load(f)
    coordinate_data = []
    for i, data in enumerate(origin_data):
        index = data["id"]
        print(index)
        code = data["code"]

        modules_locations = module_coordinate_extraction(code)
        units_locations = unit_coordinate_extraction(code, modules_locations)
        rooms_locations = room_coordinate_extraction(code, modules_locations, units_locations)

        module_str = "MODULE:\n"
        for module in modules_locations:
            module_str += "[{}|x coordinate={}|y coordinate={}|length={}|width={}]\n".format(
                module["name"], module["left_bottom_x"], module["left_bottom_y"], module["length"], module["width"]
            )

        unit_str = "UNIT:\n"
        for unit in units_locations:
            unit_str += "[{}|x coordinate={}|y coordinate={}|length={}|width={}]\n".format(
                unit["name"], unit["left_bottom_x"], unit["left_bottom_y"], unit["length"], unit["width"]
            )

        room_str = "ROOM:\n"
        for room in rooms_locations:
            room_str += "[{}|x coordinate={}|y coordinate={}|length={}|width={}]\n".format(
                room["name"], room["left_bottom_x"], room["left_bottom_y"], room["length"], room["width"]
            )

        all_str = module_str + unit_str + room_str
        all_str = all_str.strip()

        coordinate_data.append({
            "id": index,
            "modules": modules_locations,
            "units": units_locations,
            "rooms": rooms_locations,
            "coordinate_str": all_str
        })

    with open("../data/final/all_coordinate_data.json", "w", encoding="utf-8") as f:
        json.dump(coordinate_data, f, indent=4)

if __name__ == "__main__":
    main()