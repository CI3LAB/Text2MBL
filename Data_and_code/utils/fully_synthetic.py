import json
import os
import re
import random
from partially_synthetic import convert_code_to_language
from tqdm import tqdm

module_length_range = [3000, 12000]
module_width_range = [3000, 12000]
module_offset_range = [0, 3000]
room_length_range = [500, 4000]
room_width_range = [500, 4000]
room_offset_range = [0, 1200]
unit_dimensions_range = [1500, 6000]
room_direction_dimension_range = [500, 4000]
door_offset_range = [0, 1500]
door_set_dimension_range = [10, 400]
hole_dimension_range = [100, 5000]

room_range = ["bathroom", "bedroom", "kitchen", "living_room"]
direction_range = ["north", "south", "east", "west"]
alignment_range = ["north", "south", "east", "west"]
offset_direction_range = ["north", "south", "east", "west"]
open_range = ["false", "true"]
set_range = ["none", "in", "out"]
split_range = ["north-south", "west-east"]
ratio_range = ["0.5", "0.6", "0.7", "0.8", "0.9"]

# convert the string to snake case
def str2snake(s):
    return s.replace(" ", "_").lower()

# format the string, as some names are in snake case
def snake2str(s):
    parts = s.split('_')
    formatted = ' '.join(part.capitalize() for part in parts)
    return formatted

# get a random number in a range
def get_num(rrange):
    return random.randint(rrange[0], rrange[1])

# get random numbers in a range
def get_sample(rrange, k):
    indices = sorted(random.sample(range(len(rrange)), k))
    selected = [rrange[i] for i in indices]
    return selected

# get random split of a list
def get_split_list(lst, n):
    indices = sorted(random.sample(range(1, len(lst)), n - 1))
    sublists = [lst[i:j] for i, j in zip([0] + indices, indices + [len(lst)])]
    return sublists

# determine the remaining space of a module
def determine_remaining_space(module):
    north = 0
    south = 0
    east = 0
    west = 0
    whole = 0
    remaining = 0
    relative = 0
    for key in module["assignments"]:
        if "north" in key:
            north = 1
        if "south" in key:
            south = 1
        if "east" in key:
            east = 1
        if "west" in key:
            west = 1
        if "whole" in key:
            whole = 1
        if "remaining" in key:
            remaining = 1
        if "relative" in key:
            relative = 1
    remaining = ["north", "south", "east", "west", "northeast", "southeast", "southwest", "northwest", "whole", "remaining", "relative"]
    if north == 1:
        if "north" in remaining:
            remaining.remove("north")
        if "northeast" in remaining:
            remaining.remove("northeast")
        if "northwest" in remaining:
            remaining.remove("northwest")
        if "whole" in remaining:
            remaining.remove("whole")
    if south == 1:
        if "south" in remaining:
            remaining.remove("south")
        if "southeast" in remaining:
            remaining.remove("southeast")
        if "southwest" in remaining:
            remaining.remove("southwest")
        if "whole" in remaining:
            remaining.remove("whole")
    if east == 1:
        if "east" in remaining:
            remaining.remove("east")
        if "northeast" in remaining:
            remaining.remove("northeast")
        if "southeast" in remaining:
            remaining.remove("southeast")
        if "whole" in remaining:
            remaining.remove("whole")
    if west == 1:
        if "west" in remaining:
            remaining.remove("west")
        if "northwest" in remaining:
            remaining.remove("northwest")
        if "southwest" in remaining:
            remaining.remove("southwest")
        if "whole" in remaining:
            remaining.remove("whole")
    if whole == 1:
        if "whole" in remaining:
            remaining = []
    if remaining == 1:
        if "remaining" in remaining:
            remaining = []
    if relative == 1:
        if "relative" in remaining:
            remaining.remove("relative")
    
    return remaining

# assign rooms to modules
def assign_rooms(modules):
    list_modules = {module: {"object": module, "assignments": {}} for module in modules}
    num_bedroom = get_num([0, len(modules)])
    num_bathroom = get_num([0, len(modules)])
    num_kitchen = get_num([0, len(modules)])
    nums_living = list(range(0, len(modules) + 1))
    weights_living = [i * 2 for i in range(len(modules) + 1, 0, -1)]
    num_living_room = random.choices(nums_living, weights=weights_living, k=1)[0]
    available_rooms = {}
    if num_bedroom > 0:
        available_rooms["bedroom"] = []
        if num_bedroom == 1:
            available_rooms["bedroom"].append("bedroom")
        else:
            for i in range(num_bedroom):
                available_rooms["bedroom"].append("bedroom_" + str(i + 1))
    if num_bathroom > 0:
        available_rooms["bathroom"] = []
        if num_bathroom == 1:
            available_rooms["bathroom"].append("bathroom")
        else:
            for i in range(num_bathroom):
                available_rooms["bathroom"].append("bathroom_" + str(i + 1))
    if num_kitchen > 0:
        available_rooms["kitchen"] = []
        if num_kitchen == 1:
            available_rooms["kitchen"].append("kitchen")
        else:
            for i in range(num_kitchen):
                available_rooms["kitchen"].append("kitchen_" + str(i + 1))
    if num_living_room > 0:
        available_rooms["living_room"] = []
        if num_living_room == 1:
            available_rooms["living_room"].append("living_room")
        else:
            for i in range(num_living_room):
                available_rooms["living_room"].append("living_room_" + str(i + 1))
    
    available_modules = modules.copy()
    total_rooms = sum(len(rooms) for rooms in available_rooms.values())
    current_rooms = {}
    while total_rooms > 0 and available_modules:
        module_object = random.choice(available_modules)
        module = list_modules[module_object]
        available_types = [room_type for room_type in available_rooms if len(available_rooms[room_type]) > 0]
        if not available_types:
            break
        room_type = random.choice(available_types)
        remaining = determine_remaining_space(module)
        if not remaining:
            available_modules.remove(module_object)
            continue
        assignment_type = random.choice(remaining)
        
        if assignment_type == "north" or assignment_type == "south" or assignment_type == "east" or assignment_type == "west":
            room_object = available_rooms[room_type].pop(0)
            module["assignments"][assignment_type] = room_object
            if module["object"] not in current_rooms:
                current_rooms[module["object"]] = []
            current_rooms[module["object"]].append(room_object)
            total_rooms -= 1
        
        if assignment_type == "northeast" or assignment_type == "southeast" or assignment_type == "southwest" or assignment_type == "northwest":
            room_object = available_rooms[room_type].pop(0)
            module["assignments"][assignment_type] = room_object
            if module["object"] not in current_rooms:
                current_rooms[module["object"]] = []
            current_rooms[module["object"]].append(room_object)
            total_rooms -= 1
        
        if assignment_type == "whole":
            room_object = available_rooms[room_type].pop(0)
            module["assignments"][assignment_type] = room_object
            if module["object"] not in current_rooms:
                current_rooms[module["object"]] = []
            current_rooms[module["object"]].append(room_object)
            total_rooms -= 1
        
        if assignment_type == "relative":
            if module["object"] not in current_rooms or len(current_rooms[module["object"]]) == 0:
                continue
            room_object = available_rooms[room_type].pop(0)
            anchor_room = random.choice(current_rooms[module["object"]])
            module["assignments"][assignment_type] = (room_object, anchor_room)
            if module["object"] not in current_rooms:
                current_rooms[module["object"]] = []
            current_rooms[module["object"]].append(room_object)
            total_rooms -= 1
        
        if assignment_type == "remaining":
            if module["object"] not in current_rooms or len(current_rooms[module["object"]]) == 0:
                continue
            room_object = available_rooms[room_type].pop(0)
            module["assignments"][assignment_type] = room_object
            if module["object"] not in current_rooms:
                current_rooms[module["object"]] = []
            current_rooms[module["object"]].append(room_object)
            total_rooms -= 1
    
    return list_modules

def get_code_for_split_module(object_name):
    split_template = "List<Module> new_modules = Utils.SplitModule(document: document, module: {module}, direction: \"{direction}\", ratio: {ratio});"
    assignment_template_1 = "Module {object} = new_modules[0];"
    assignment_template_2 = "Module {object} = new_modules[1];"

    ratio_weight = [0.5, 0.2, 0.1, 0.1, 0.1]
    ratio = random.choices(ratio_range, weights=ratio_weight, k=1)[0]

    direction = random.choice(split_range)
    if direction == "north-south":
        object_1 = object_name + "_west"
        object_2 = object_name + "_east"
    else: # "west-east"
        object_1 = object_name + "_north"
        object_2 = object_name + "_south"

    split_code = split_template.format(module=object_name, direction=direction, ratio=ratio)
    assignment_code_1 = assignment_template_1.format(object=object_1)
    assignment_code_2 = assignment_template_2.format(object=object_2)
    return [split_code, assignment_code_1, assignment_code_2], object_1, object_2

def get_code_for_merge_modules(modules):
    merge_template = "Utils.MergeModules(document: document, modules: new List<Module> {{ {modules} }});"
    modules = ", ".join(modules)
    merge_code = merge_template.format(modules=modules)
    return [merge_code]

def get_code_for_modules():
    module_absolute_template = "Module {object} = new Module(document: document, name: \"{name}\", point: initial_point, length: {length}, width: {width});"
    module_relative_template = "Module {object} = new Module(document: document, name: \"{name}\", module: {module}, direction: \"{direction}\", length: {length}, width: {width}, alignment: \"{alignment}\", offset_direction: \"{offset_direction}\", offset: {offset});"
    
    lines = []
    current_modules = []

    numbers = [1, 2, 3, 4, 5]
    weights = [2, 4, 6, 2, 1]
    module_num = random.choices(numbers, weights=weights, k=1)[0]

    # judge whether to split or merge
    split = False
    split_index = 0
    merge = False
    if random.random() < 0.2:
        split = True
        split_index = random.randint(1, module_num)
    if module_num > 1 and random.random() < 0.2:
        merge = True

    for i in range(1, module_num + 1):
        if i == 1:
            if module_num == 1:
                name = "Module"
            else:
                name = "Module 1"
            object_name = str2snake(name)
            length = get_num(module_length_range)
            width = get_num(module_width_range)
            lines.append(module_absolute_template.format(object=object_name, name=name, length=length, width=width))
            current_modules.append(object_name)
        else:
            name = "Module " + str(i)
            object_name = str2snake(name)
            module = random.choice(current_modules)
            direction = random.choice(direction_range)
            length = get_num(module_length_range)
            width = get_num(module_width_range)
            choices = ["default", "alignment", "offset"]
            choice = random.choice(choices)
            if choice == "default":
                alignment = "none"
                offset_direction = "none"
                offset = 0
            elif choice == "alignment":
                alignment = random.choice(alignment_range)
                offset_direction = "none"
                offset = 0
            else: # choice == "offset"
                alignment = random.choice(alignment_range)
                offset_direction = random.choice(offset_direction_range)
                offset = get_num(module_offset_range)
            lines.append(module_relative_template.format(object=object_name, name=name, module=module, direction=direction, length=length, width=width, alignment=alignment, offset_direction=offset_direction, offset=offset))
            current_modules.append(object_name)
        if split and i == split_index:
            split_code, split_1, split_2 = get_code_for_split_module(object_name)
            lines += split_code
            current_modules.remove(object_name)
            current_modules.append(split_1)
            current_modules.append(split_2)
            split = False

    if merge:
        merge_num = [i for i in range(2, len(current_modules) + 1)]
        merge_weights = [2 * i for i in range(2, len(current_modules) + 1)]
        num_module = random.choices(merge_num, weights=merge_weights, k=1)[0]
        merged_modules = get_sample(current_modules, num_module)
        merge_code = get_code_for_merge_modules(merged_modules)
        lines += merge_code
    
    return lines, current_modules

def get_code_for_unit(current_modules):
    unit_template = "Unit {object} = new Unit(document: document, name: \"{name}\", modules: new List<Module> {{ {modules} }});"
    unit_direction_template = "Unit {object} = new Unit(document: document, name: \"{name}\", modules: new List<Module> {{ {modules} }}, direction: \"{direction}\", dimensions: new List<double> {{ {dimensions} }});"

    lines = []
    current_units = []
    unit_modules = {}

    nums_unit = [1, 2, 3, 4]
    weights = [8, 4, 4, 2]
    unit_num = random.choices(nums_unit, weights=weights, k=1)[0]
    unit_num = min(unit_num, len(current_modules))
    unit_list = get_split_list(current_modules, unit_num)
    if unit_num == 1:
        unit_name = ["Unit"]
    else:
        unit_name = ["Unit " + str(i) for i in range(1, unit_num + 1)]
    for i in range(len(unit_name)):
        template_list = [unit_template, unit_direction_template]
        template_weight = [0.7, 0.3]
        template = random.choices(template_list, weights=template_weight, k=1)[0]
        if template == unit_template:
            modules = ", ".join(unit_list[i])
            object_name = str2snake(unit_name[i])
            code = template.format(object=object_name, name=unit_name[i], modules=modules)
            lines.append(code)
            current_units.append(object_name)
            if object_name not in unit_modules:
                unit_modules[object_name] = []
            for module in unit_list[i]:
                unit_modules[object_name].append(module)
        else: # unit_direction_template
            modules = ", ".join(unit_list[i])
            object_name = str2snake(unit_name[i])
            direction = random.choice(direction_range)
            dimensions = [get_num(unit_dimensions_range) for _ in range(len(unit_list[i]))]
            dimensions = ", ".join([str(d) for d in dimensions])
            code = template.format(object=object_name, name=unit_name[i], modules=modules, direction=direction, dimensions=dimensions)
            lines.append(code)
            current_units.append(object_name)
            if object_name not in unit_modules:
                unit_modules[object_name] = []
            for module in unit_list[i]:
                unit_modules[object_name].append(module)
    
    return lines, unit_modules

def get_code_for_room(unit_modules):
    room_unit_template = "Room {object} = new Room(document: document, name: \"{name}\", unit: {unit}, regular: {regular});"
    room_module_unit_template = "Room {object} = new Room(document: document, name: \"{name}\", module: {module}, unit: {unit}, regular: {regular});"
    room_unit_direction_template = "Room {object} = new Room(document: document, name: \"{name}\", unit: {unit}, direction: \"{direction}\", dimension: {dimension}, open: {open});"
    room_module_unit_direction_template = "Room {object} = new Room(document: document, name: \"{name}\", module: {module}, unit: {unit}, direction: \"{direction}\", dimension: {dimension}, open: {open});"
    room_unit_corner_template = "Room {object} = new Room(document: document, name: \"{name}\", unit: {unit}, corner: \"{corner}\", length: {length}, width: {width}, offset_direction: \"{offset_direction}\", offset: {offset}, open: {open});"
    room_module_unit_corner_template = "Room {object} = new Room(document: document, name: \"{name}\", module: {module}, unit: {unit}, corner: \"{corner}\", length: {length}, width: {width}, offset_direction: \"{offset_direction}\", offset: {offset}, open: {open});"
    room_relative_template = "Room {object} = new Room(document: document, name: \"{name}\", unit: {unit}, room: {room}, direction: \"{direction}\", length: {length}, width: {width}, alignment: \"{alignment}\", offset_direction: \"{offset_direction}\", offset: {offset}, open: {open});"

    lines = []
    current_rooms = []

    for unit in unit_modules:
        module_rooms = assign_rooms(unit_modules[unit])
        for module_object in module_rooms:
            module = module_rooms[module_object]
            assignments = module["assignments"]
            for assignment in assignments:
                if assignment == "north" or assignment == "south" or assignment == "east" or assignment == "west":
                    room_object = module["assignments"][assignment]
                    room_name = snake2str(room_object)
                    dimension = get_num(room_direction_dimension_range)
                    open_weights = [0.2, 0.8]
                    open = random.choices(open_range, weights=open_weights, k=1)[0]
                    if random.random() < 0.3:
                        code = room_unit_direction_template.format(object=room_object, name=room_name, unit=unit, direction=assignment, dimension=dimension, open=open)
                    else:
                        code = room_module_unit_direction_template.format(object=room_object, name=room_name, module=module["object"], unit=unit, direction=assignment, dimension=dimension, open=open)
                    lines.append(code)
                    current_rooms.append(room_object)
                elif assignment == "northeast" or assignment == "southeast" or assignment == "southwest" or assignment == "northwest":
                    room_object = module["assignments"][assignment]
                    room_name = snake2str(room_object)
                    length = get_num(room_length_range)
                    width = get_num(room_width_range)
                    choices = ["default", "offset"]
                    choice = random.choice(choices)
                    if choice == "default":
                        offset_direction = "none"
                        offset = 0
                    else: # offset
                        if assignment == "northeast":
                            offset_direction = random.choice(["south", "west"])
                        if assignment == "southeast":
                            offset_direction = random.choice(["north", "west"])
                        if assignment == "southwest":
                            offset_direction = random.choice(["north", "east"])
                        if assignment == "northwest":
                            offset_direction = random.choice(["south", "east"])
                        offset = get_num(room_offset_range)
                    open_weights = [0.2, 0.8]
                    open = random.choices(open_range, weights=open_weights, k=1)[0]
                    if random.random() < 0.3:
                        code = room_unit_corner_template.format(object=room_object, name=room_name, unit=unit, corner=assignment, length=length, width=width, offset_direction=offset_direction, offset=offset, open=open)
                    else:
                        code = room_module_unit_corner_template.format(object=room_object, name=room_name, module=module["object"], unit=unit, corner=assignment, length=length, width=width, offset_direction=offset_direction, offset=offset, open=open)
                    lines.append(code)
                    current_rooms.append(room_object)
                elif assignment == "whole":
                    room_object = module["assignments"][assignment]
                    room_name = snake2str(room_object)
                    regular = "true"
                    if random.random() < 0.3:
                        code = room_unit_template.format(object=room_object, name=room_name, unit=unit, regular=regular)
                    else:
                        code = room_module_unit_template.format(object=room_object, name=room_name, module=module["object"], unit=unit, regular=regular)
                    lines.append(code)
                    current_rooms.append(room_object)
                elif assignment == "remaining":
                    room_object = module["assignments"][assignment]
                    room_name = snake2str(room_object)
                    regular = "false"
                    if random.random() < 0.3:
                        code = room_unit_template.format(object=room_object, name=room_name, unit=unit, regular=regular)
                    else:
                        code = room_module_unit_template.format(object=room_object, name=room_name, module=module["object"], unit=unit, regular=regular)
                    lines.append(code)
                    current_rooms.append(room_object)
                elif assignment == "relative":
                    room_object, anchor_room = module["assignments"][assignment]
                    room_name = snake2str(room_object)
                    length = get_num(room_length_range)
                    width = get_num(room_width_range)
                    choices = ["default", "alignment", "offset"]
                    choice = random.choice(choices)
                    if choice == "default":
                        alignment = "none"
                        offset_direction = "none"
                        offset = 0
                    elif choice == "alignment":
                        alignment = random.choice(alignment_range)
                        offset_direction = "none"
                        offset = 0
                    else: # choice == "offset"
                        alignment = random.choice(alignment_range)
                        offset_direction = random.choice(offset_direction_range)
                        offset = get_num(room_offset_range)
                    open_weights = [0.2, 0.8]
                    open = random.choices(open_range, weights=open_weights, k=1)[0]
                    code = room_relative_template.format(object=room_object, name=room_name, unit=unit, room=anchor_room, direction=assignment, length=length, width=width, alignment=alignment, offset_direction=offset_direction, offset=offset, open=open)
                    lines.append(code)
                    current_rooms.append(room_object)
        
    return lines, current_rooms

def get_code_for_door(current_modules, current_rooms):
    door_module_template = "Utils.CreateDoorForModule(document: document, module: {module}, direction: \"{direction}\", alignment: \"{alignment}\", offset: {offset}, set: \"{set}\", set_dimension: {set_dimension});"
    door_mid_module_template = "Utils.CreateDoorOnMidpointForModule(document: document, module: {module}, direction: \"{direction}\", set: \"{set}\", set_dimension: {set_dimension});"
    door_room_template = "Utils.CreateDoorForRoom(document: document, room: {room}, direction: \"{direction}\", alignment: \"{alignment}\", offset: {offset}, set: \"{set}\", set_dimension: {set_dimension});"
    door_mid_room_template = "Utils.CreateDoorOnMidpointForRoom(document: document, room: {room}, direction: \"{direction}\", set: \"{set}\", set_dimension: {set_dimension});"

    lines = []

    for module in current_modules:
        if random.random() < 0.6:
            continue
        template = random.choice(["default", "offset", "mid"])
        if template == "default":
            direction = random.choice(direction_range)
            alignment = random.choice(alignment_range)
            offset = 0
            set = random.choice(set_range)
            if set != "none":
                set_dimension = get_num(door_set_dimension_range)
            else:
                set_dimension = 0
            code = door_module_template.format(module=module, direction=direction, alignment=alignment, offset=offset, set=set, set_dimension=set_dimension)
        if template == "offset":
            direction = random.choice(direction_range)
            alignment = random.choice(alignment_range)
            offset = get_num(door_offset_range)
            set = random.choice(set_range)
            if set != "none":
                set_dimension = get_num(door_set_dimension_range)
            else:
                set_dimension = 0
            code = door_module_template.format(module=module, direction=direction, alignment=alignment, offset=offset, set=set, set_dimension=set_dimension)
        if template == "mid":
            direction = random.choice(direction_range)
            set = random.choice(set_range)
            if set != "none":
                set_dimension = get_num(door_set_dimension_range)
            else:
                set_dimension = 0
            code = door_mid_module_template.format(module=module, direction=direction, set=set, set_dimension=set_dimension)
        lines.append(code)
    
    for room in current_rooms:
        if random.random() < 0.6:
            continue
        template = random.choice(["default", "offset", "mid"])
        if template == "default":
            direction = random.choice(direction_range)
            alignment = random.choice(alignment_range)
            offset = 0
            set = random.choice(set_range)
            if set != "none":
                set_dimension = get_num(door_set_dimension_range)
            else:
                set_dimension = 0
            code = door_room_template.format(room=room, direction=direction, alignment=alignment, offset=offset, set=set, set_dimension=set_dimension)
        if template == "offset":
            direction = random.choice(direction_range)
            alignment = random.choice(alignment_range)
            offset = get_num(door_offset_range)
            set = random.choice(set_range)
            if set != "none":
                set_dimension = get_num(door_set_dimension_range)
            else:
                set_dimension = 0
            code = door_room_template.format(room=room, direction=direction, alignment=alignment, offset=offset, set=set, set_dimension=set_dimension)
        if template == "mid":
            direction = random.choice(direction_range)
            set = random.choice(set_range)
            if set != "none":
                set_dimension = get_num(door_set_dimension_range)
            else:
                set_dimension = 0
            code = door_mid_room_template.format(room=room, direction=direction, set=set, set_dimension=set_dimension)
        lines.append(code)
    
    return lines

def get_code_for_hole(current_modules):
    hole_template = "Utils.CreateHole(document: document, module: {}, direction: {}, alignment: {}, offset: {}, dimension: {});"

    lines = []

    for module in current_modules:
        if random.random() < 0.8:
            continue
        template = random.choice(["default", "offset"])
        if template == "default":
            direction = random.choice(direction_range)
            alignment = random.choice(alignment_range)
            offset = 0
            dimension = get_num(hole_dimension_range)
            code = hole_template.format(module=module, direction=direction, alignment=alignment, offset=offset, dimension=dimension)
        if template == "offset":
            direction = random.choice(direction_range)
            alignment = random.choice(alignment_range)
            offset = get_num(door_offset_range)
            dimension = get_num(hole_dimension_range)
            code = hole_template.format(module=module, direction=direction, alignment=alignment, offset=offset, dimension=dimension)
        lines.append(code)

    return lines

def get_all_codes(num_instance):
    all_data = []
    for i in tqdm(range(num_instance)):
        idx = str("fully_synthetic_" + str(i + 1))
        module_code, current_modules = get_code_for_modules()
        unit_code, unit_modules = get_code_for_unit(current_modules)
        room_code, current_rooms = get_code_for_room(unit_modules)
        door_code = get_code_for_door(current_modules, current_rooms)
        hole_code = get_code_for_hole(current_modules)
        code = module_code + unit_code + room_code + door_code + hole_code
        code = {str(i+1): code[i].strip() for i in range(len(code))}
        description = convert_code_to_language(code)
        all_data.append({"id": idx,
                         "code": code,
                         "description": description})
    return all_data

def main():
    fully_synthetic_path = "../data/final_w_document/fully_synthetic_data.json"
    num_instance = 3000

    all_data = get_all_codes(num_instance)
    
    with open(fully_synthetic_path, "w", encoding="utf-8") as f:
        json.dump(all_data, f, indent=4, ensure_ascii=False)

    print("Fully synthetic data has been generated successfully!")

if __name__ == "__main__":
    main()