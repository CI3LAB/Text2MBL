using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace NL2CMBL
{
    internal class Room
    {
        Document document;
        UV central_point;
        List<UV> boundary_points;
        Level level;
        Unit unit;
        string name;

        // constructor of Room class to create a room in an unit's module
        public Room(Document document, string name, Module module, Unit unit, bool regular=true)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            if (regular == true)
            {
                this.document = document;
                UV point_1 = module.GetSouthwestPoint();
                UV point_1_temp = new UV(point_1.U + 0.25, point_1.V + 0.25);
                UV point_2 = module.GetSoutheastPoint();
                UV point_2_temp = new UV(point_2.U - 0.25, point_2.V + 0.25);
                UV point_3 = module.GetNortheastPoint();
                UV point_3_temp = new UV(point_3.U - 0.25, point_3.V - 0.25);
                UV point_4 = module.GetNorthwestPoint();
                UV point_4_temp = new UV(point_4.U + 0.25, point_4.V - 0.25);

                Wall wall_1 = Utils.GetWallByTwoPoints(document, point_1_temp, point_2_temp);
                if (wall_1 == null)
                {
                    wall_1 = Utils.CreateWall(this.document, point_1_temp, point_2_temp);
                }
                Wall wall_2 = Utils.GetWallByTwoPoints(document, point_2_temp, point_3_temp);
                if (wall_2 == null)
                {
                    wall_2 = Utils.CreateWall(this.document, point_2_temp, point_3_temp);
                }
                Wall wall_3 = Utils.GetWallByTwoPoints(document, point_3_temp, point_4_temp);
                if (wall_3 == null)
                {
                    wall_3 = Utils.CreateWall(this.document, point_3_temp, point_4_temp);
                }
                Wall wall_4 = Utils.GetWallByTwoPoints(document, point_4_temp, point_1_temp);
                if (wall_4 == null)
                {
                    wall_4 = Utils.CreateWall(this.document, point_4_temp, point_1_temp);
                }

                this.central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);
                this.boundary_points = new List<UV>
                {
                    point_1,
                    point_2,
                    point_3,
                    point_4
                };
                this.level = level;
                this.name = name;
                Autodesk.Revit.DB.Architecture.Room room = null;
                using (Transaction tr = new Transaction(document, "create_room"))
                {
                    tr.Start();
                    room = document.Create.NewRoom(level, this.central_point);
                    room.Name = name;
                    document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                    tr.Commit();
                }

                this.unit = unit;
                this.unit.AddRoom(this);
            }
            else // regular == false
            {
                // get minimun rectangle bound of the unit
                double xmin = double.MaxValue, ymin = double.MaxValue, xmax = double.MinValue, ymax = double.MinValue;
                foreach (UV point in module.GetBoundaryPoints())
                {
                    if (point.U < xmin)
                    {
                        xmin = (float)point.U;
                    }
                    if (point.U > xmax)
                    {
                        xmax = (float)point.U;
                    }
                    if (point.V < ymin)
                    {
                        ymin = (float)point.V;
                    }
                    if (point.V > ymax)
                    {
                        ymax = (float)point.V;
                    }
                }

                UV central_point = new UV((xmin + xmax) / 2, (ymin + ymax) / 2);

                while (true)
                {
                    bool isInsideRoom = false;
                    foreach (Room rr in unit.GetRooms())
                    {
                        if (Utils.PointInRectangle(central_point, rr.GetBoundaryPoints()[0], rr.GetBoundaryPoints()[1], rr.GetBoundaryPoints()[2], rr.GetBoundaryPoints()[3]))
                        {
                            isInsideRoom = true;
                            break;
                        }
                    }
                    if (isInsideRoom == true)
                    {
                        central_point = new UV(central_point.U + 100, central_point.V + 100);
                    }
                    else
                    {
                        break;
                    }
                }

                this.central_point = central_point;
                this.level = level;
                this.boundary_points = new List<UV>
                {
                    new UV(xmin, ymin),
                    new UV(xmax, ymin),
                    new UV(xmax, ymax),
                    new UV(xmin, ymax)
                };

                Autodesk.Revit.DB.Architecture.Room room = null;
                using (Transaction tr = new Transaction(document, "create_room"))
                {
                    tr.Start();
                    room = document.Create.NewRoom(level, this.central_point);
                    room.Name = name;
                    document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                    tr.Commit();
                }

                this.unit = unit;
                this.unit.AddRoom(this);
            }
        }

        // constructor of Room class to create a room in an unit
        public Room(Document document, string name, Unit unit, bool regular=true)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            if (regular == true)
            {
                this.document = document;
                UV point_1 = unit.GetSouthwestPoint();
                UV point_2 = unit.GetSoutheastPoint();
                UV point_3 = unit.GetNortheastPoint();
                UV point_4 = unit.GetNorthwestPoint();

                this.central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);
                this.boundary_points = new List<UV>
                {
                    point_1,
                    point_2,
                    point_3,
                    point_4
                };
                this.level = level;
                this.name = name;
                Autodesk.Revit.DB.Architecture.Room room = null;
                using (Transaction tr = new Transaction(document, "create_room"))
                {
                    tr.Start();
                    room = document.Create.NewRoom(level, this.central_point);
                    room.Name = name;
                    document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                    tr.Commit();
                }

                this.unit = unit;
                this.unit.AddRoom(this);
            }
            else // regular == false
            {
                // get minimun rectangle bound of the unit
                double xmin = double.MaxValue, ymin = double.MaxValue, xmax = double.MinValue, ymax = double.MinValue;
                foreach (UV point in unit.GetBoundaryPoints())
                {
                    if (point.U < xmin)
                    {
                        xmin = (float)point.U;
                    }
                    if (point.U > xmax)
                    {
                        xmax = (float)point.U;
                    }
                    if (point.V < ymin)
                    {
                        ymin = (float)point.V;
                    }
                    if (point.V > ymax)
                    {
                        ymax = (float)point.V;
                    }
                }

                UV central_point = new UV((xmin + xmax) / 2, (ymin + ymax) / 2);

                while (true)
                {
                    bool isInsideRoom = false;
                    foreach (Room rr in unit.GetRooms())
                    {
                        if (Utils.PointInRectangle(central_point, rr.GetBoundaryPoints()[0], rr.GetBoundaryPoints()[1], rr.GetBoundaryPoints()[2], rr.GetBoundaryPoints()[3]))
                        {
                            isInsideRoom = true;
                            break;
                        }
                    }
                    if (isInsideRoom == true)
                    {
                        central_point = new UV(central_point.U + 1, central_point.V + 1);
                    }
                    else
                    {
                        break;
                    }
                }

                this.central_point = central_point;
                this.level = level;
                this.boundary_points = new List<UV>
                {
                    new UV(xmin, ymin),
                    new UV(xmax, ymin),
                    new UV(xmax, ymax),
                    new UV(xmin, ymax)
                };

                Autodesk.Revit.DB.Architecture.Room room = null;
                using (Transaction tr = new Transaction(document, "create_room"))
                {
                    tr.Start();
                    room = document.Create.NewRoom(level, this.central_point);
                    room.Name = name;
                    document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                    tr.Commit();
                }

                this.unit = unit;
                this.unit.AddRoom(this);
            }
        }

        // constructor of Room class given the located unit, the central point, the length, and the width of the room
        public Room(Document document, string name, Unit unit, UV central_point, double length, double width)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            central_point = new UV(Utils.Mm2foot(central_point.U), Utils.Mm2foot(central_point.V));
            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);

            UV b_point_1 = new UV(central_point.U - length / 2, central_point.V - width / 2);
            UV b_point_2 = new UV(central_point.U + length / 2, central_point.V - width / 2);
            UV b_point_3 = new UV(central_point.U + length / 2, central_point.V + width / 2);
            UV b_point_4 = new UV(central_point.U - length / 2, central_point.V + width / 2);

            double min_x = central_point.U - length / 2 + 0.25;
            double max_x = central_point.U + length / 2 - 0.25;
            double min_y = central_point.V - width / 2 + 0.25;
            double max_y = central_point.V + width / 2 - 0.25;

            this.document = document;
            this.central_point = central_point;
            this.boundary_points = new List<UV>
            {
                b_point_1,
                b_point_2,
                b_point_3,
                b_point_4
            };
            this.level = level;
            this.name = name;

            UV point_1 = new UV(min_x, min_y);
            UV point_2 = new UV(max_x, min_y);
            UV point_3 = new UV(max_x, max_y);
            UV point_4 = new UV(min_x, max_y);

            Wall wall_1 = Utils.GetWallByTwoPoints(document, point_1, point_2);
            if (wall_1 == null)
            {
                wall_1 = Utils.CreateWall(this.document, point_1, point_2);
            }
            Wall wall_2 = Utils.GetWallByTwoPoints(document, point_2, point_3);
            if (wall_2 == null)
            {
                wall_2 = Utils.CreateWall(this.document, point_2, point_3);
            }
            Wall wall_3 = Utils.GetWallByTwoPoints(document, point_3, point_4);
            if (wall_3 == null)
            {
                wall_3 = Utils.CreateWall(this.document, point_3, point_4);
            }
            Wall wall_4 = Utils.GetWallByTwoPoints(document, point_4, point_1);
            if (wall_4 == null)
            {
                wall_4 = Utils.CreateWall(this.document, point_4, point_1);
            }
            Autodesk.Revit.DB.Architecture.Room room = null;
            using (Transaction tr = new Transaction(document, "create_room"))
            {
                tr.Start();
                room = document.Create.NewRoom(level, this.central_point);
                room.Name = name;
                document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                tr.Commit();
            }

            this.unit = unit;
            this.unit.AddRoom(this);
        }

        // constructor of Room class given the located unit, the direction of the room in the module, and the dimension of the room
        public Room(Document document, string name, Unit unit, string direction, double dimension, bool open=false)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            dimension = Utils.Mm2foot(dimension);

            this.document = document;
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
            if (direction == "south")
            {
                point_1 = unit.GetSouthwestPoint();
                point_2 = unit.GetSoutheastPoint();
                point_3 = new UV(point_2.U, point_2.V + dimension);
                point_4 = new UV(point_1.U, point_1.V + dimension);
            }
            else if (direction == "north")
            {
                point_1 = unit.GetNorthwestPoint();
                point_2 = unit.GetNortheastPoint();
                point_3 = new UV(point_2.U, point_2.V - dimension);
                point_4 = new UV(point_1.U, point_1.V - dimension);
            }
            else if (direction == "east")
            {
                point_1 = unit.GetSoutheastPoint();
                point_2 = unit.GetNortheastPoint();
                point_3 = new UV(point_2.U - dimension, point_2.V);
                point_4 = new UV(point_1.U - dimension, point_1.V);
            }
            else // direction == "west"
            {
                point_1 = unit.GetSouthwestPoint();
                point_2 = unit.GetNorthwestPoint();
                point_3 = new UV(point_2.U + dimension, point_2.V);
                point_4 = new UV(point_1.U + dimension, point_1.V);
            }
            this.central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);
            this.boundary_points = new List<UV>
            {
                point_1,
                point_2,
                point_3,
                point_4
            };
            this.level = level;
            this.name = name;

            double min_x = Math.Min(point_1.U, Math.Min(point_2.U, Math.Min(point_3.U, point_4.U))) + 0.25;
            double max_x = Math.Max(point_1.U, Math.Max(point_2.U, Math.Max(point_3.U, point_4.U))) - 0.25;
            double min_y = Math.Min(point_1.V, Math.Min(point_2.V, Math.Min(point_3.V, point_4.V))) + 0.25;
            double max_y = Math.Max(point_1.V, Math.Max(point_2.V, Math.Max(point_3.V, point_4.V))) - 0.25;

            point_1 = new UV(min_x, min_y);
            point_2 = new UV(max_x, min_y);
            point_3 = new UV(max_x, max_y);
            point_4 = new UV(min_x, max_y);

            Utils.DeletAllShortWallGivenPoints(document, point_1, point_2);
            Wall wall_1 = Utils.GetWallByTwoPoints(document, point_1, point_2);
            if (wall_1 == null)
            {
                wall_1 = Utils.CreateWall(this.document, point_1, point_2);
            }
            Utils.DeletAllShortWallGivenPoints(document, point_2, point_3);
            Wall wall_2 = Utils.GetWallByTwoPoints(document, point_2, point_3);
            if (wall_2 == null)
            {
                wall_2 = Utils.CreateWall(this.document, point_2, point_3);
            }
            Utils.DeletAllShortWallGivenPoints(document, point_3, point_4);
            Wall wall_3 = Utils.GetWallByTwoPoints(document, point_3, point_4);
            if (wall_3 == null)
            {
                wall_3 = Utils.CreateWall(this.document, point_3, point_4);
            }
            Utils.DeletAllShortWallGivenPoints(document, point_4, point_1);
            Wall wall_4 = Utils.GetWallByTwoPoints(document, point_4, point_1);
            if (wall_4 == null)
            {
                wall_4 = Utils.CreateWall(this.document, point_4, point_1);
            }

            if (open == true)
            {
                if (direction == "north")
                {
                    Utils.DeleteWallGivenWall(document, wall_1);
                }
                else if (direction == "east")
                {
                    Utils.DeleteWallGivenWall(document, wall_4);
                }
                else if (direction == "south")
                {
                    Utils.DeleteWallGivenWall(document, wall_3);
                }
                else // corner == "west"
                {
                    Utils.DeleteWallGivenWall(document, wall_2);
                }
            }

            Autodesk.Revit.DB.Architecture.Room room = null;
            using (Transaction tr = new Transaction(document, "create_room"))
            {
                tr.Start();

                if (open == true)
                {
                    if (direction == "north")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt2 = new XYZ(point_2.U, point_2.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (direction == "east")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt2 = new XYZ(point_4.U, point_4.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (direction == "south")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_3.U, point_3.V, 0);
                        XYZ pt2 = new XYZ(point_4.U, point_4.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else // direction == "west"
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_2.U, point_2.V, 0);
                        XYZ pt2 = new XYZ(point_3.U, point_3.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                }

                room = document.Create.NewRoom(level, this.central_point);
                room.Name = name;
                document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                tr.Commit();
            }

            this.unit = unit;
            this.unit.AddRoom(this);
        }

        // constructor of Room class given the located module and unit, the direction of the room in the module, and the length of the room
        public Room(Document document, string name, Module module, Unit unit, string direction, double dimension, bool open=false)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            dimension = Utils.Mm2foot(dimension);

            this.document = document;
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
            if (direction == "south")
            {
                point_1 = module.GetSouthwestPoint();
                point_2 = module.GetSoutheastPoint();
                point_3 = new UV(point_2.U, point_2.V + dimension);
                point_4 = new UV(point_1.U, point_1.V + dimension);
            }
            else if (direction == "north")
            {
                point_1 = module.GetNorthwestPoint();
                point_2 = module.GetNortheastPoint();
                point_3 = new UV(point_2.U, point_2.V - dimension);
                point_4 = new UV(point_1.U, point_1.V - dimension);
            }
            else if (direction == "east")
            {
                point_1 = module.GetSoutheastPoint();
                point_2 = module.GetNortheastPoint();
                point_3 = new UV(point_2.U - dimension, point_2.V);
                point_4 = new UV(point_1.U - dimension, point_1.V);
            }
            else // direction == "west"
            {
                point_1 = module.GetSouthwestPoint();
                point_2 = module.GetNorthwestPoint();
                point_3 = new UV(point_2.U + dimension, point_2.V);
                point_4 = new UV(point_1.U + dimension, point_1.V);
            }
            this.central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);
            this.boundary_points = new List<UV>
            {
                point_1,
                point_2,
                point_3,
                point_4
            };
            this.level = level;
            this.name = name;

            double min_x = Math.Min(point_1.U, Math.Min(point_2.U, Math.Min(point_3.U, point_4.U))) + 0.25;
            double max_x = Math.Max(point_1.U, Math.Max(point_2.U, Math.Max(point_3.U, point_4.U))) - 0.25;
            double min_y = Math.Min(point_1.V, Math.Min(point_2.V, Math.Min(point_3.V, point_4.V))) + 0.25;
            double max_y = Math.Max(point_1.V, Math.Max(point_2.V, Math.Max(point_3.V, point_4.V))) - 0.25;

            point_1 = new UV(min_x, min_y);
            point_2 = new UV(max_x, min_y);
            point_3 = new UV(max_x, max_y);
            point_4 = new UV(min_x, max_y);

            Utils.DeletAllShortWallGivenPoints(document, point_1, point_2);
            Wall wall_1 = Utils.GetWallByTwoPoints(document, point_1, point_2);
            if (wall_1 == null)
            {
                wall_1 = Utils.CreateWall(this.document, point_1, point_2);
            }
            Utils.DeletAllShortWallGivenPoints(document, point_2, point_3);
            Wall wall_2 = Utils.GetWallByTwoPoints(document, point_2, point_3);
            if (wall_2 == null)
            {
                wall_2 = Utils.CreateWall(this.document, point_2, point_3);
            }
            Utils.DeletAllShortWallGivenPoints(document, point_3, point_4);
            Wall wall_3 = Utils.GetWallByTwoPoints(document, point_3, point_4);
            if (wall_3 == null)
            {
                wall_3 = Utils.CreateWall(this.document, point_3, point_4);
            }
            Utils.DeletAllShortWallGivenPoints(document, point_4, point_1);
            Wall wall_4 = Utils.GetWallByTwoPoints(document, point_4, point_1);
            if (wall_4 == null)
            {
                wall_4 = Utils.CreateWall(this.document, point_4, point_1);
            }

            if (open == true)
            {
                if (direction == "north")
                {
                    Utils.DeleteWallGivenWall(document, wall_1);
                }
                else if (direction == "east")
                {
                    Utils.DeleteWallGivenWall(document, wall_4);
                }
                else if (direction == "south")
                {
                    Utils.DeleteWallGivenWall(document, wall_3);
                }
                else // corner == "west"
                {
                    Utils.DeleteWallGivenWall(document, wall_2);
                }
            }

            Autodesk.Revit.DB.Architecture.Room room = null;
            using (Transaction tr = new Transaction(document, "create_room"))
            {
                tr.Start();

                if (open == true)
                {
                    if (direction == "north")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt2 = new XYZ(point_2.U, point_2.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (direction == "east")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt2 = new XYZ(point_4.U, point_4.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (direction == "south")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_3.U, point_3.V, 0);
                        XYZ pt2 = new XYZ(point_4.U, point_4.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else // direction == "west"
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_2.U, point_2.V, 0);
                        XYZ pt2 = new XYZ(point_3.U, point_3.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                }

                room = document.Create.NewRoom(level, this.central_point);
                room.Name = name;
                document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                tr.Commit();
            }

            this.unit = unit;
            this.unit.AddRoom(this);
        }

        // constructor of Room class given the located unit, the corner orientation of the room in the module, and the length and width
        public Room(Document document, string name, Unit unit, string corner, double length, double width, string offset_direction="none", double offset = 0, bool open = false)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);
            offset = Utils.Mm2foot(offset);

            this.document = document;
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
            if (corner == "southeast")
            {
                point_1 = unit.GetSoutheastPoint(); // none
                if (offset_direction == "north")
                {
                    point_1 = new UV(point_1.U, point_1.V + offset);
                }
                if (offset_direction == "west")
                {
                    point_1 = new UV(point_1.U - offset, point_1.V);
                }
                point_2 = new UV(point_1.U - length, point_1.V);
                point_3 = new UV(point_1.U - length, point_1.V + width);
                point_4 = new UV(point_1.U, point_1.V + width);
            }
            else if (corner == "southwest")
            {
                point_1 = unit.GetSouthwestPoint();
                if (offset_direction == "north")
                {
                    point_1 = new UV(point_1.U, point_1.V + offset);
                }
                if (offset_direction == "east")
                {
                    point_1 = new UV(point_1.U + offset, point_1.V);
                }
                point_2 = new UV(point_1.U, point_1.V + width);
                point_3 = new UV(point_1.U + length, point_1.V + width);
                point_4 = new UV(point_1.U + length, point_1.V);
            }
            else if (corner == "northwest")
            {
                point_1 = unit.GetNorthwestPoint();
                if (offset_direction == "south")
                {
                    point_1 = new UV(point_1.U, point_1.V - offset);
                }
                if (offset_direction == "east")
                {
                    point_1 = new UV(point_1.U + offset, point_1.V);
                }
                point_2 = new UV(point_1.U + length, point_1.V);
                point_3 = new UV(point_1.U + length, point_1.V - width);
                point_4 = new UV(point_1.U, point_1.V - width);
            }
            else // corner == "northeast"
            {
                point_1 = unit.GetNortheastPoint();
                if (offset_direction == "south")
                {
                    point_1 = new UV(point_1.U, point_1.V - offset);
                }
                if (offset_direction == "west")
                {
                    point_1 = new UV(point_1.U - offset, point_1.V);
                }
                point_2 = new UV(point_1.U, point_1.V - width);
                point_3 = new UV(point_1.U - length, point_1.V - width);
                point_4 = new UV(point_1.U - length, point_1.V);
            }
            this.central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);
            this.boundary_points = new List<UV>
            {
                point_1,
                point_2,
                point_3,
                point_4
            };
            this.level = level;
            this.name = name;

            double min_x = Math.Min(point_1.U, Math.Min(point_2.U, Math.Min(point_3.U, point_4.U))) + 0.25;
            double max_x = Math.Max(point_1.U, Math.Max(point_2.U, Math.Max(point_3.U, point_4.U))) - 0.25;
            double min_y = Math.Min(point_1.V, Math.Min(point_2.V, Math.Min(point_3.V, point_4.V))) + 0.25;
            double max_y = Math.Max(point_1.V, Math.Max(point_2.V, Math.Max(point_3.V, point_4.V))) - 0.25;

            point_1 = new UV(min_x, min_y);
            point_2 = new UV(max_x, min_y);
            point_3 = new UV(max_x, max_y);
            point_4 = new UV(min_x, max_y);

            Wall wall_1 = Utils.GetWallByTwoPoints(document, point_1, point_2);
            if (wall_1 == null)
            {
                wall_1 = Utils.CreateWall(this.document, point_1, point_2);
            }
            Wall wall_2 = Utils.GetWallByTwoPoints(document, point_2, point_3);
            if (wall_2 == null)
            {
                wall_2 = Utils.CreateWall(this.document, point_2, point_3);
            }
            Wall wall_3 = Utils.GetWallByTwoPoints(document, point_3, point_4);
            if (wall_3 == null)
            {
                wall_3 = Utils.CreateWall(this.document, point_3, point_4);
            }
            Wall wall_4 = Utils.GetWallByTwoPoints(document, point_4, point_1);
            if (wall_4 == null)
            {
                wall_4 = Utils.CreateWall(this.document, point_4, point_1);
            }

            if (open == true)
            {
                if (corner == "northwest")
                {
                    Utils.DeleteWallGivenWall(document, wall_1);
                    Utils.DeleteWallGivenWall(document, wall_2);
                }
                else if (corner == "northeast")
                {
                    Utils.DeleteWallGivenWall(document, wall_1);
                    Utils.DeleteWallGivenWall(document, wall_4);
                }
                else if (corner == "southeast")
                {
                    Utils.DeleteWallGivenWall(document, wall_3);
                    Utils.DeleteWallGivenWall(document, wall_4);
                }
                else // corner == "southwest"
                {
                    Utils.DeleteWallGivenWall(document, wall_2);
                    Utils.DeleteWallGivenWall(document, wall_3);
                }
            }

            Autodesk.Revit.DB.Architecture.Room room = null;
            using (Transaction tr = new Transaction(document, "create_room"))
            {
                tr.Start();
                UV central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);

                if (open == true)
                {
                    if (corner == "southeast")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_3.U, point_3.V, 0);
                        XYZ pt2 = new XYZ(point_4.U, point_4.V, 0);
                        XYZ pt3 = new XYZ(point_1.U, point_1.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (corner == "southwest")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_2.U, point_2.V, 0);
                        XYZ pt2 = new XYZ(point_3.U, point_3.V, 0);
                        XYZ pt3 = new XYZ(point_4.U, point_4.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (corner == "northwest")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt2 = new XYZ(point_2.U, point_2.V, 0);
                        XYZ pt3 = new XYZ(point_3.U, point_3.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else // corner == "northeast"
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_4.U, point_4.V, 0);
                        XYZ pt2 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt3 = new XYZ(point_2.U, point_2.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                }

                room = document.Create.NewRoom(level, this.central_point);
                room.Name = name;
                document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                tr.Commit();
            }

            this.unit = unit;
            this.unit.AddRoom(this);
        }

        // constructor of Room class given the located module and unit, the corner orientation of the room in the module, and the length and width
        public Room(Document document, string name, Module module, Unit unit, string corner, double length, double width, string offset_direction="none", double offset = 0, bool open = false)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);
            offset = Utils.Mm2foot(offset);

            this.document = document;
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
            if (corner == "southeast")
            {
                point_1 = module.GetSoutheastPoint(); // none
                if (offset_direction == "north")
                {
                    point_1 = new UV(point_1.U, point_1.V + offset);
                }
                if (offset_direction == "west")
                {
                    point_1 = new UV(point_1.U - offset, point_1.V);
                }
                point_2 = new UV(point_1.U - length, point_1.V);
                point_3 = new UV(point_1.U - length, point_1.V + width);
                point_4 = new UV(point_1.U, point_1.V + width);
            }
            else if (corner == "southwest")
            {
                point_1 = module.GetSouthwestPoint();
                if (offset_direction == "north")
                {
                    point_1 = new UV(point_1.U, point_1.V + offset);
                }
                if (offset_direction == "east")
                {
                    point_1 = new UV(point_1.U + offset, point_1.V);
                }
                point_2 = new UV(point_1.U, point_1.V + width);
                point_3 = new UV(point_1.U + length, point_1.V + width);
                point_4 = new UV(point_1.U + length, point_1.V);
            }
            else if (corner == "northwest")
            {
                point_1 = module.GetNorthwestPoint();
                if (offset_direction == "south")
                {
                    point_1 = new UV(point_1.U, point_1.V - offset);
                }
                if (offset_direction == "east")
                {
                    point_1 = new UV(point_1.U + offset, point_1.V);
                }
                point_2 = new UV(point_1.U + length, point_1.V);
                point_3 = new UV(point_1.U + length, point_1.V - width);
                point_4 = new UV(point_1.U, point_1.V - width);
            }
            else // corner == "northeast"
            {
                point_1 = module.GetNortheastPoint();
                if (offset_direction == "south")
                {
                    point_1 = new UV(point_1.U, point_1.V - offset);
                }
                if (offset_direction == "west")
                {
                    point_1 = new UV(point_1.U - offset, point_1.V);
                }
                point_2 = new UV(point_1.U, point_1.V - width);
                point_3 = new UV(point_1.U - length, point_1.V - width);
                point_4 = new UV(point_1.U - length, point_1.V);
            }
            this.central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);
            this.boundary_points = new List<UV>
            {
                point_1,
                point_2,
                point_3,
                point_4
            };
            this.level = level;
            this.name = name;

            double min_x = Math.Min(point_1.U, Math.Min(point_2.U, Math.Min(point_3.U, point_4.U))) + 0.25;
            double max_x = Math.Max(point_1.U, Math.Max(point_2.U, Math.Max(point_3.U, point_4.U))) - 0.25;
            double min_y = Math.Min(point_1.V, Math.Min(point_2.V, Math.Min(point_3.V, point_4.V))) + 0.25;
            double max_y = Math.Max(point_1.V, Math.Max(point_2.V, Math.Max(point_3.V, point_4.V))) - 0.25;

            point_1 = new UV(min_x, min_y);
            point_2 = new UV(max_x, min_y);
            point_3 = new UV(max_x, max_y);
            point_4 = new UV(min_x, max_y);

            Wall wall_1 = Utils.GetWallByTwoPoints(document, point_1, point_2);
            if (wall_1 == null)
            {
                wall_1 = Utils.CreateWall(this.document, point_1, point_2);
            }
            Wall wall_2 = Utils.GetWallByTwoPoints(document, point_2, point_3);
            if (wall_2 == null)
            {
                wall_2 = Utils.CreateWall(this.document, point_2, point_3);
            }
            Wall wall_3 = Utils.GetWallByTwoPoints(document, point_3, point_4);
            if (wall_3 == null)
            {
                wall_3 = Utils.CreateWall(this.document, point_3, point_4);
            }
            Wall wall_4 = Utils.GetWallByTwoPoints(document, point_4, point_1);
            if (wall_4 == null)
            {
                wall_4 = Utils.CreateWall(this.document, point_4, point_1);
            }

            if (open == true)
            {
                if (corner == "northwest")
                {
                    Utils.DeleteWallGivenWall(document, wall_1);
                    Utils.DeleteWallGivenWall(document, wall_2);
                }
                else if (corner == "northeast")
                {
                    Utils.DeleteWallGivenWall(document, wall_1);
                    Utils.DeleteWallGivenWall(document, wall_4);
                }
                else if (corner == "southeast")
                {
                    Utils.DeleteWallGivenWall(document, wall_3);
                    Utils.DeleteWallGivenWall(document, wall_4);
                }
                else // corner == "southwest"
                {
                    Utils.DeleteWallGivenWall(document, wall_2);
                    Utils.DeleteWallGivenWall(document, wall_3);
                }
            }

            Autodesk.Revit.DB.Architecture.Room room = null;
            using (Transaction tr = new Transaction(document, "create_room"))
            {
                tr.Start();
                UV central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);

                if (open == true)
                {
                    if (corner == "southeast")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_3.U, point_3.V, 0);
                        XYZ pt2 = new XYZ(point_4.U, point_4.V, 0);
                        XYZ pt3 = new XYZ(point_1.U, point_1.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (corner == "southwest")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_2.U, point_2.V, 0);
                        XYZ pt2 = new XYZ(point_3.U, point_3.V, 0);
                        XYZ pt3 = new XYZ(point_4.U, point_4.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else if (corner == "northwest")
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt2 = new XYZ(point_2.U, point_2.V, 0);
                        XYZ pt3 = new XYZ(point_3.U, point_3.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                    else // corner == "northeast"
                    {
                        CurveArray curveArray = new CurveArray();
                        XYZ pt1 = new XYZ(point_4.U, point_4.V, 0);
                        XYZ pt2 = new XYZ(point_1.U, point_1.V, 0);
                        XYZ pt3 = new XYZ(point_2.U, point_2.V, 0);
                        curveArray.Append(Line.CreateBound(pt1, pt2));
                        curveArray.Append(Line.CreateBound(pt2, pt3));
                        ModelCurveArray lines = document.Create.NewRoomBoundaryLines(document.ActiveView.SketchPlane, curveArray, document.ActiveView);
                    }
                }

                room = document.Create.NewRoom(level, this.central_point);
                room.Name = name;
                document.Create.NewRoomTag(new LinkElementId(room.Id), this.central_point, document.ActiveView.Id);
                tr.Commit();
            }

            this.unit = unit;
            this.unit.AddRoom(this);
        }

        // constructor of Room class given an adjacent room in the unit
        public Room(Document document, string name, Unit unit, Room room, string direction, double length, double width, string alignment="none", string offset_direction = "none", double offset = 0, bool open = false)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);
            offset = Utils.Mm2foot(offset);

            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;

            if (offset_direction == "south" || offset_direction == "west")
            {
                offset = -offset;
            }

            if (direction == "north")
            {
                UV point_west = room.GetNorthwestPoint();
                UV point_east = room.GetNortheastPoint();
                point_west = new UV(point_west.U + offset, point_west.V - 0.5);
                point_east = new UV(point_east.U + offset, point_east.V - 0.5);
                if (alignment == "west")
                {
                    point_1 = new UV(point_west.U, point_west.V);
                    point_2 = new UV(point_west.U + length, point_west.V);
                    point_3 = new UV(point_west.U + length, point_west.V + width);
                    point_4 = new UV(point_west.U, point_west.V + width);
                }
                else // alignment == "east" or "none"
                {
                    point_1 = new UV(point_east.U, point_east.V);
                    point_2 = new UV(point_east.U - length, point_east.V);
                    point_3 = new UV(point_east.U - length, point_east.V + width);
                    point_4 = new UV(point_east.U, point_east.V + width);
                }
            }
            else if (direction == "south")
            {
                UV point_west = room.GetSouthwestPoint();
                UV point_east = room.GetSoutheastPoint();
                point_west = new UV(point_west.U + offset, point_west.V + 0.5);
                point_east = new UV(point_east.U + offset, point_east.V + 0.5);
                if (alignment == "west")
                {
                    point_1 = new UV(point_west.U, point_west.V);
                    point_2 = new UV(point_west.U + length, point_west.V);
                    point_3 = new UV(point_west.U + length, point_west.V - width);
                    point_4 = new UV(point_west.U, point_west.V - width);
                }
                else // alignment == "east" or "none"
                {
                    point_1 = new UV(point_east.U, point_east.V);
                    point_2 = new UV(point_east.U, point_east.V - width);
                    point_3 = new UV(point_east.U - length, point_east.V - width);
                    point_4 = new UV(point_east.U - length, point_east.V);
                }
            }
            else if (direction == "west")
            {
                UV point_south = room.GetSouthwestPoint();
                UV point_north = room.GetNorthwestPoint();
                point_south = new UV(point_south.U + 0.5, point_south.V + offset);
                point_north = new UV(point_north.U + 0.5, point_north.V + offset);
                if (alignment == "south")
                {
                    point_1 = new UV(point_south.U, point_south.V);
                    point_2 = new UV(point_south.U - length, point_south.V);
                    point_3 = new UV(point_south.U - length, point_south.V + width);
                    point_4 = new UV(point_south.U, point_south.V + width);
                }
                else // alignment == "north" or "none"
                {
                    point_1 = new UV(point_north.U, point_north.V);
                    point_2 = new UV(point_north.U, point_north.V - width);
                    point_3 = new UV(point_north.U - length, point_north.V - width);
                    point_4 = new UV(point_north.U - length, point_north.V);
                }
            }
            else
            { // direction == "east"
                UV point_south = room.GetSoutheastPoint();
                UV point_north = room.GetNortheastPoint();
                point_south = new UV(point_south.U - 0.5, point_south.V + offset);
                point_north = new UV(point_north.U - 0.5, point_north.V + offset);
                if (alignment == "south")
                {
                    point_1 = new UV(point_south.U, point_south.V);
                    point_2 = new UV(point_south.U + length, point_south.V);
                    point_3 = new UV(point_south.U + length, point_south.V + width);
                    point_4 = new UV(point_south.U, point_south.V + width);
                }
                else // alignment == "north" or "none"
                {
                    point_1 = new UV(point_north.U, point_north.V);
                    point_2 = new UV(point_north.U + length, point_north.V);
                    point_3 = new UV(point_north.U + length, point_north.V - width);
                    point_4 = new UV(point_north.U, point_north.V - width);
                }
            }

            UV b_point_1 = point_1;
            UV b_point_2 = point_2;
            UV b_point_3 = point_3;
            UV b_point_4 = point_4;

            double min_x = Math.Min(b_point_1.U, Math.Min(b_point_2.U, Math.Min(b_point_3.U, b_point_4.U))) + 0.25;
            double max_x = Math.Max(b_point_1.U, Math.Max(b_point_2.U, Math.Max(b_point_3.U, b_point_4.U))) - 0.25;
            double min_y = Math.Min(b_point_1.V, Math.Min(b_point_2.V, Math.Min(b_point_3.V, b_point_4.V))) + 0.25;
            double max_y = Math.Max(b_point_1.V, Math.Max(b_point_2.V, Math.Max(b_point_3.V, b_point_4.V))) - 0.25;

            point_1 = new UV(min_x, min_y);
            point_2 = new UV(max_x, min_y);
            point_3 = new UV(max_x, max_y);
            point_4 = new UV(min_x, max_y);

            this.document = document;
            this.level = level;
            this.boundary_points = new List<UV>
            {
                b_point_1,
                b_point_2,
                b_point_3,
                b_point_4
            };
            this.name = name;
            this.central_point = Utils.MidPointForRectangle(b_point_1, b_point_2, b_point_3, b_point_4);

            Wall wall_1 = Utils.GetWallByTwoPoints(document, point_1, point_2);
            if (wall_1 == null)
            {
                wall_1 = Utils.CreateWall(this.document, point_1, point_2);
            }
            Wall wall_2 = Utils.GetWallByTwoPoints(document, point_2, point_3);
            if (wall_2 == null)
            {
                wall_2 = Utils.CreateWall(this.document, point_2, point_3);
            }
            Wall wall_3 = Utils.GetWallByTwoPoints(document, point_3, point_4);
            if (wall_3 == null)
            {
                wall_3 = Utils.CreateWall(this.document, point_3, point_4);
            }
            Wall wall_4 = Utils.GetWallByTwoPoints(document, point_4, point_1);
            if (wall_4 == null)
            {
                wall_4 = Utils.CreateWall(this.document, point_4, point_1);
            }

            if (open == true)
            {
                Utils.DeleteWallGivenWall(document, wall_1);
                Utils.DeleteWallGivenWall(document, wall_2);
                Utils.DeleteWallGivenWall(document, wall_3);
                Utils.DeleteWallGivenWall(document, wall_4);
            }

            Autodesk.Revit.DB.Architecture.Room new_room = null;
            using (Transaction tr = new Transaction(document, "create_room"))
            {
                tr.Start();
                UV central_point = Utils.MidPointForRectangle(point_1, point_2, point_3, point_4);
                new_room = document.Create.NewRoom(level, this.central_point);
                new_room.Name = name;
                document.Create.NewRoomTag(new LinkElementId(new_room.Id), this.central_point, document.ActiveView.Id);
                tr.Commit();
            }

            this.unit = unit;
            this.unit.AddRoom(this);
        }

        // get name of the module
        public string GetName()
        {
            return this.name;
        }

        // get level of the module
        public Level GetLevel()
        {
            return this.level;
        }

        // get central point of the room
        public UV GetCentralPoint()
        {
            return this.central_point;
        }

        // get the located unit of the room
        public Unit GetUnit()
        {
            return this.unit;
        }

        // get boundary points of the room
        public List<UV> GetBoundaryPoints()
        {
            return this.boundary_points;
        }

        // get length
        public double GetLength()
        {
            UV point_1 = this.GetSoutheastPoint();
            UV point_2 = this.GetSouthwestPoint();
            return point_1.U - point_2.U;
        }

        // get width
        public double GetWidth()
        {
            UV point_1 = this.GetSouthwestPoint();
            UV point_2 = this.GetNorthwestPoint();
            return point_2.V - point_1.V;
        }

        // get the southeast point of the room
        public UV GetSoutheastPoint()
        {
            List<double> Us = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Us.Add(point.U);
            }
            Us.Sort();
            List<double> Vs = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Vs.Add(point.V);
            }
            Vs.Sort();
            return new UV(Us[Us.Count() - 1], Vs[0]);
        }

        // get the southwest point of the room
        public UV GetSouthwestPoint()
        {
            List<double> Us = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Us.Add(point.U);
            }
            Us.Sort();
            List<double> Vs = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Vs.Add(point.V);
            }
            Vs.Sort();
            return new UV(Us[0], Vs[0]);
        }

        // get the northwest point of the room
        public UV GetNorthwestPoint()
        {
            List<double> Us = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Us.Add(point.U);
            }
            Us.Sort();
            List<double> Vs = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Vs.Add(point.V);
            }
            Vs.Sort();
            return new UV(Us[0], Vs[Vs.Count() - 1]);
        }

        // get the northeast point of the room
        public UV GetNortheastPoint()
        {
            List<double> Us = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Us.Add(point.U);
            }
            Us.Sort();
            List<double> Vs = new List<double>();
            foreach (UV point in this.boundary_points)
            {
                Vs.Add(point.V);
            }
            Vs.Sort();
            return new UV(Us[Us.Count() - 1], Vs[Vs.Count() - 1]);
        }

        // get the east wall of the module
        public Wall GetEastWall()
        {
            UV point_1 = GetSoutheastPoint();
            point_1 = new UV(point_1.U - 0.25, point_1.V + 0.25);
            UV point_2 = GetNortheastPoint();
            point_2 = new UV(point_2.U - 0.25, point_2.V - 0.25);
            return Utils.GetWallByTwoPoints(this.document, point_1, point_2);
        }

        // get the south wall of the module
        public Wall GetSouthWall()
        {
            UV point_1 = GetSoutheastPoint();
            point_1 = new UV(point_1.U - 0.25, point_1.V + 0.25);
            UV point_2 = GetSouthwestPoint();
            point_2 = new UV(point_2.U + 0.25, point_2.V + 0.25);
            return Utils.GetWallByTwoPoints(this.document, point_1, point_2);
        }

        // get the west wall of the module
        public Wall GetWestWall()
        {
            UV point_1 = GetSouthwestPoint();
            point_1 = new UV(point_1.U + 0.25, point_1.V + 0.25);
            UV point_2 = GetNorthwestPoint();
            point_2 = new UV(point_2.U + 0.25, point_2.V - 0.25);
            return Utils.GetWallByTwoPoints(this.document, point_1, point_2);
        }

        // get the north wall of the module
        public Wall GetNorthWall()
        {
            UV point_1 = GetNortheastPoint();
            point_1 = new UV(point_1.U - 0.25, point_1.V - 0.25);
            UV point_2 = GetNorthwestPoint();
            point_2 = new UV(point_2.U + 0.25, point_2.V - 0.25);
            return Utils.GetWallByTwoPoints(this.document, point_1, point_2);
        }
    }
}
