using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Collections.Generic;
using System.Linq;

namespace NL2CMBL
{
    [TransactionAttribute(TransactionMode.Manual)]
    [RegenerationAttribute(RegenerationOption.Manual)]
    public class MainClass : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document document = uidoc.Document;
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");
            UV initial_point = new UV(0, 0);

            // code here
            Module module_1 = new Module(document: document, name: "Module 1", point: initial_point, length: 2008, width: 6005);
            Module module_2 = new Module(document: document, name: "Module 2", module: module_1, direction: "east", length: 1975, width: 6005, alignment: "none", offset_direction: "none", offset: 0);
            Utils.MergeModules(document: document, new List<Module> { module_1, module_2 });
            Unit unit = new Unit(document: document, name: "Unit", modules: new List<Module> { module_1, module_2 });
            Room bathroom = new Room(document: document, name: "Bathroom", unit: unit, corner: "northwest", length: 2008, width: 2356, offset_direction: "none", offset: 0, open: false);
            Room kitchen = new Room(document: document, name: "Kitchen", unit: unit, corner: "southeast", length: 1727, width: 2046, offset_direction: "none", offset: 0, open: true);
            Room living_room = new Room(document: document, name: "Living Room", unit: unit, regular: false);
            Utils.CreateDoorForRoom(document: document, room: bathroom, direction: "east", alignment: "south", offset: 0, set: "none", set_dimension: 0);
            Utils.CreateDoorOnMidpointForModule(document: document, module: module_2, direction: "north", set: "none", set_dimension: 0);

            return Result.Succeeded;
        }
    }
}
