using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Threading.Tasks;

namespace NL2CMBL
{
    internal class Utils
    {
        // convert foot to mm
        public static double Foot2mm(double feet)
        {
            double millimeters = feet * 304.8;
            return millimeters;
        }

        // convert mm to foot
        public static double Mm2foot(double millimeters)
        {
            double feet = millimeters / 304.8;
            return feet;
        }

        // determine whether two 3-dimensional points are equal
        public static bool IsEqual(XYZ point_1, XYZ point_2)
        {
            if (point_1.X == point_2.X && point_1.Y == point_2.Y && point_1.Z == point_2.Z)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        // calculate the midpoint of a line consisting of two 2-dimensional points
        public static UV MidPointForLine(UV point_1, UV point_2)
        {
            UV midPoint = new UV((point_1.U + point_2.U) / 2, (point_1.V + point_2.V) / 2);
            return midPoint;
        }

        // calculate the midpoint of a rectangle consisting of four 2-dimensional points
        public static UV MidPointForRectangle(UV point_1, UV point_2, UV point_3, UV point_4)
        {
            UV midPoint = new UV((point_1.U + point_2.U + point_3.U + point_4.U) / 4, (point_1.V + point_2.V + point_3.V + point_4.V) / 4);
            return midPoint;
        }

        // calculate the midpoint of a wall
        public static UV MidPointForWall(Wall wall)
        {
            XYZ startPoint = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
            XYZ endPoint = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
            UV midPoint = new UV((startPoint.X + endPoint.X) / 2, (startPoint.Y + endPoint.Y) / 2);
            return midPoint;
        }

        // create a wall with two 2-dimensional boundary points of the wall
        public static Wall CreateWall(Document document, UV point_1, UV point_2)
        {
            if (point_1.U == point_2.U)
            {
                if (Math.Abs(point_1.V - point_2.V) <= 0.001)
                {
                    return null;
                }
            }
            else if (point_1.V == point_2.V)
            {
                if (Math.Abs(point_1.U - point_2.U) <= 0.001)
                {
                    return null;
                }
            }
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");
            WallType wallType = new FilteredElementCollector(document)
                .OfClass(typeof(WallType))
                .WhereElementIsElementType()
                .Cast<WallType>()
                .FirstOrDefault(x => x.Name == "Wall-Ret_152.4"); // Set your own selected wall type in your Revit
            Wall wall = null;
            using (Transaction tr = new Transaction(document, "create_wall"))
            {
                tr.Start();
                wall = Wall.Create(document, Line.CreateBound(new XYZ(point_1.U, point_1.V, 0), new XYZ(point_2.U, point_2.V, 0)), level.Id, false);
                wall.get_Parameter(BuiltInParameter.WALL_ATTR_ROOM_BOUNDING).Set(1);
                wall.WallType = wallType;
                // wall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set(name);
                tr.Commit();
            }
            return wall;
        }

        // delete a wall given its 2-dimensional start point and end point
        public static void DeleteWallGivenPoints(Document document, UV startPoint, UV endPoint)
        {
            XYZ startPoint_3d = new XYZ(startPoint.U, startPoint.V, 0);
            XYZ endPoint_3d = new XYZ(endPoint.U, endPoint.V, 0);
            Wall wall = new FilteredElementCollector(document)
                .OfClass(typeof(Wall))
                .WhereElementIsNotElementType()
                .Cast<Wall>()
                .FirstOrDefault(x => IsEqual((x.Location as LocationCurve).Curve.GetEndPoint(0), startPoint_3d) && IsEqual((x.Location as LocationCurve).Curve.GetEndPoint(1), endPoint_3d) || IsEqual((x.Location as LocationCurve).Curve.GetEndPoint(1), startPoint_3d) && IsEqual((x.Location as LocationCurve).Curve.GetEndPoint(0), endPoint_3d));
            if (wall != null)
            {
                using (Transaction tr = new Transaction(document, "delete_wall"))
                {
                    tr.Start();
                    document.Delete(wall.Id);
                    tr.Commit();
                }
            }
        }

        // delete a wall given a specific wall
        public static void DeleteWallGivenWall(Document document, Wall wall)
        {
            if (wall != null)
            {
                using (Transaction tr = new Transaction(document, "delete_wall"))
                {
                    tr.Start();
                    document.Delete(wall.Id);
                    tr.Commit();
                }
            }
        }

        // create a floor with four 2-dimensional boundary points
        public static Floor CreateFloor(Document document, UV point_1, UV point_2, UV point_3, UV point_4)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            double max_x = Math.Max(point_1.U, Math.Max(point_2.U, Math.Max(point_3.U, point_4.U)));
            double min_x = Math.Min(point_1.U, Math.Min(point_2.U, Math.Min(point_3.U, point_4.U)));
            double max_y = Math.Max(point_1.V, Math.Max(point_2.V, Math.Max(point_3.V, point_4.V)));
            double min_y = Math.Min(point_1.V, Math.Min(point_2.V, Math.Min(point_3.V, point_4.V)));

            XYZ point_1_3d = new XYZ(min_x, min_y, 0);
            XYZ point_2_3d = new XYZ(min_x, max_y, 0);
            XYZ point_3_3d = new XYZ(max_x, max_y, 0);
            XYZ point_4_3d = new XYZ(max_x, min_y, 0);
            Curve line_1 = Line.CreateBound(point_1_3d, point_2_3d);
            Curve line_2 = Line.CreateBound(point_2_3d, point_3_3d);
            Curve line_3 = Line.CreateBound(point_3_3d, point_4_3d);
            Curve line_4 = Line.CreateBound(point_4_3d, point_1_3d);
            List<Curve> curves = new List<Curve>() { line_1, line_2, line_3, line_4 };
            CurveLoop curveLoop = CurveLoop.Create(curves);
            IList<CurveLoop> curveLoop_l = new List<CurveLoop>() { curveLoop };
            FloorType floorType = new FilteredElementCollector(document)
                .OfClass(typeof(FloorType))
                .WhereElementIsElementType()
                .Cast<FloorType>()
                .FirstOrDefault(x => x.Name == "Floor_Timber_22Cbd-225Joist"); // Set your own selected floor type in your Revit
            Floor floor = null;
            using (Transaction tr = new Transaction(document, "create_floor"))
            {
                tr.Start();
                floor = Floor.Create(document, curveLoop_l, floorType.Id, level.Id);
                // floor.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set(name);
                tr.Commit();
            }
            return floor;
        }

        // create a door based on a module
        public static void CreateDoorForModule(Document document, Module module, string direction, string alignment, double offset=0, string set = "none", double set_dimension = 0)
        {
            offset = Mm2foot(offset + 580);
            double wall_dimension = Mm2foot(500);
            set_dimension = Mm2foot(set_dimension);
            Wall wall;
            UV point;
            if (direction == "south")
            {
                wall = module.GetSouthWall();
                if (alignment == "west")
                {
                    point = module.GetSouthwestPoint();
                    point = new UV(point.U + offset, point.V);
                }
                else if (alignment == "east")
                {
                    point = module.GetSoutheastPoint();
                    point = new UV(point.U - offset, point.V);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V + set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V + set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "north")
            {
                wall = module.GetNorthWall();
                if (alignment == "west")
                {
                    point = module.GetNorthwestPoint();
                    point = new UV(point.U + offset, point.V);
                }
                else if (alignment == "east")
                {
                    point = module.GetNortheastPoint();
                    point = new UV(point.U - offset, point.V);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V - set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V - set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "west")
            {
                wall = module.GetWestWall();
                if (alignment == "north")
                {
                    point = module.GetNorthwestPoint();
                    point = new UV(point.U, point.V - offset);
                }
                else if (alignment == "south")
                {
                    point = module.GetSouthwestPoint();
                    point = new UV(point.U, point.V + offset);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                // point = new UV(MidPointForWall(wall).U, point.V);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U + set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U + set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "east")
            {
                wall = module.GetEastWall();
                if (alignment == "north")
                {
                    point = module.GetNortheastPoint();
                    point = new UV(point.U, point.V - offset);
                }
                else if (alignment == "south")
                {
                    point = module.GetSoutheastPoint();
                    point = new UV(point.U, point.V + offset);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U - set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U - set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else
            {
                wall = module.GetEastWall();
                point = MidPointForWall(wall);
            }

            CreateDoor(document, point, wall);
        }

        // create a door on the midpoint of a wall of a module
        public static void CreateDoorOnMidpointForModule(Document document, Module module, string direction, string set = "none", double set_dimension = 0)
        {
            double wall_dimension = Mm2foot(500);
            set_dimension = Mm2foot(set_dimension);
            Wall wall;
            UV point;
            if (direction == "south")
            {
                wall = module.GetSouthWall();
                UV point_1 = module.GetSoutheastPoint();
                UV point_2 = module.GetSouthwestPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V + set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V + set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "north")
            {
                wall = module.GetNorthWall();
                UV point_1 = module.GetNortheastPoint();
                UV point_2 = module.GetNorthwestPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V - set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V - set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "west")
            {
                wall = module.GetWestWall();
                UV point_1 = module.GetNorthwestPoint();
                UV point_2 = module.GetSouthwestPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U + set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U + set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "east")
            {
                wall = module.GetEastWall();
                UV point_1 = module.GetNortheastPoint();
                UV point_2 = module.GetSoutheastPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U - set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U - set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else
            {
                wall = module.GetEastWall();
                point = MidPointForWall(wall);
            }

            CreateDoor(document, point, wall);
        }
        
        // create a door based on a room
        public static void CreateDoorForRoom(Document document, Room room, string direction, string alignment, double offset=0, string set = "none", double set_dimension=0)
        {
            offset = Mm2foot(offset + 500) + 0.25;
            double wall_dimension = Mm2foot(500);
            set_dimension = Mm2foot(set_dimension);
            Wall wall;
            UV point;
            if (direction == "south")
            {
                wall = room.GetSouthWall();
                if (alignment == "west")
                {
                    point = room.GetSouthwestPoint();
                    point = new UV(point.U + offset, point.V + 0.25);
                }
                else if (alignment == "east")
                {
                    point = room.GetSoutheastPoint();
                    point = new UV(point.U - offset, point.V + 0.25);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V + set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V + set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X,end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "north")
            {
                wall = room.GetNorthWall();
                if (alignment == "west")
                {
                    point = room.GetNorthwestPoint();
                    point = new UV(point.U + offset, point.V - 0.25);
                }
                else if (alignment == "east")
                {
                    point = room.GetNortheastPoint();
                    point = new UV(point.U - offset, point.V - 0.25);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V - set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V - set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "west")
            {
                wall = room.GetWestWall();
                if (alignment == "north")
                {
                    point = room.GetNorthwestPoint();
                    point = new UV(point.U + 0.25, point.V - offset);
                }
                else if (alignment == "south")
                {
                    point = room.GetSouthwestPoint();
                    point = new UV(point.U + 0.25, point.V + offset);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U + set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U + set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "east")
            {
                wall = room.GetEastWall();
                if (alignment == "north")
                {
                    point = room.GetNortheastPoint();
                    point = new UV(point.U - 0.25, point.V - offset);
                }
                else if (alignment == "south")
                {
                    point = room.GetSoutheastPoint();
                    point = new UV(point.U - 0.25, point.V + offset);
                }
                else
                {
                    point = MidPointForWall(wall);
                }
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U - set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U - set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else
            {
                wall = room.GetEastWall();
                point = MidPointForWall(wall);
            }

            CreateDoor(document, point, wall);
        }

        // create a door on the midpoint of a wall of a room
        public static void CreateDoorOnMidpointForRoom(Document document, Room room, string direction, string set = "none", double set_dimension = 0)
        {
            double wall_dimension = Mm2foot(500);
            set_dimension = Mm2foot(set_dimension);
            Wall wall;
            UV point;
            if (direction == "south")
            {
                wall = room.GetSouthWall();
                UV point_1 = room.GetSoutheastPoint();
                UV point_2 = room.GetSouthwestPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V + set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V + set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "north")
            {
                wall = room.GetNorthWall();
                UV point_1 = room.GetNortheastPoint();
                UV point_2 = room.GetNorthwestPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U - wall_dimension, point.V);
                    UV in_end_point = new UV(point.U + wall_dimension, point.V);
                    UV start_point = new UV(point.U - wall_dimension, point.V - set_dimension);
                    UV end_point = new UV(point.U + wall_dimension, point.V - set_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_x = Math.Min(wall_start.X, wall_end.X);
                    double end_x = Math.Max(wall_start.X, wall_end.X);
                    UV wall_start_point = new UV(start_x, wall_start.Y);
                    UV wall_end_point = new UV(end_x, wall_end.Y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_y_1 = Math.Min(wall_start_1.Y, wall_end_1.Y);
                        double end_y_1 = Math.Max(wall_start_1.Y, wall_end_1.Y);
                        UV wall_start_point_1 = new UV(wall_start_1.X, start_y_1);
                        UV wall_end_point_1 = new UV(wall_end_1.X, end_y_1);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "west")
            {
                wall = room.GetWestWall();
                UV point_1 = room.GetNorthwestPoint();
                UV point_2 = room.GetSouthwestPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U + set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U + set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, in_start_point);
                        CreateWall(document, start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, in_end_point);
                        CreateWall(document, end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else if (direction == "east")
            {
                wall = room.GetEastWall();
                UV point_1 = room.GetNortheastPoint();
                UV point_2 = room.GetSoutheastPoint();
                point = MidPointForLine(point_1, point_2);
                if (set != "none")
                {
                    UV in_start_point = new UV(point.U, point.V - wall_dimension);
                    UV in_end_point = new UV(point.U, point.V + wall_dimension);
                    UV start_point = new UV(point.U - set_dimension, point.V - wall_dimension);
                    UV end_point = new UV(point.U - set_dimension, point.V + wall_dimension);
                    XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                    double start_y = Math.Min(wall_start.Y, wall_end.Y);
                    double end_y = Math.Max(wall_start.Y, wall_end.Y);
                    UV wall_start_point = new UV(wall_start.X, start_y);
                    UV wall_end_point = new UV(wall_end.X, end_y);
                    Wall wall_1 = GetWallByTwoPoints(document, in_start_point, start_point);
                    if (wall_1 == null)
                    {
                        wall_1 = CreateWall(document, in_start_point, start_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_1.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_1);
                        CreateWall(document, wall_start_point_1, start_point);
                        CreateWall(document, in_start_point, wall_end_point_1);
                    }
                    Wall wall_2 = GetWallByTwoPoints(document, end_point, in_end_point);
                    if (wall_2 == null)
                    {
                        wall_2 = CreateWall(document, end_point, in_end_point);
                    }
                    else
                    {
                        XYZ wall_start_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(0);
                        XYZ wall_end_1 = (wall_2.Location as LocationCurve).Curve.GetEndPoint(1);
                        double start_x_1 = Math.Min(wall_start_1.X, wall_end_1.X);
                        double end_x_1 = Math.Max(wall_start_1.X, wall_end_1.X);
                        UV wall_start_point_1 = new UV(start_x_1, wall_start_1.Y);
                        UV wall_end_point_1 = new UV(end_x_1, wall_end_1.Y);
                        DeleteWallGivenWall(document, wall_2);
                        CreateWall(document, wall_start_point_1, end_point);
                        CreateWall(document, in_end_point, wall_end_point_1);
                    }
                    Wall wall_3 = GetWallByTwoPoints(document, start_point, end_point);
                    if (wall_3 == null)
                    {
                        wall_3 = CreateWall(document, start_point, end_point);
                    }
                    DeleteWallGivenPoints(document, wall_start_point, wall_end_point);
                    Wall wall_4 = GetWallByTwoPoints(document, wall_start_point, in_start_point);
                    if (wall_4 == null)
                    {
                        wall_4 = CreateWall(document, wall_start_point, in_start_point);
                    }
                    Wall wall_5 = GetWallByTwoPoints(document, in_end_point, wall_end_point);
                    if (wall_5 == null)
                    {
                        wall_5 = CreateWall(document, in_end_point, wall_end_point);
                    }
                    point = MidPointForWall(wall_3);
                    wall = wall_3;
                }
            }
            else
            {
                wall = room.GetEastWall();
                point = MidPointForWall(wall);
            }

            CreateDoor(document, point, wall);
        }

        // create a door with one 2-dimensional point and the wall that the door is on
        public static FamilyInstance CreateDoor(Document document, UV point, Wall wall)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            XYZ point_3d = new XYZ(point.U, point.V, 0);
            FamilySymbol symbol = new FilteredElementCollector(document)
                .OfClass(typeof(FamilySymbol))
                .WhereElementIsElementType()
                .Cast<FamilySymbol>()
                .FirstOrDefault(x => x.FamilyName == "Doors_IntSgl"); // Set your own selected door type in your Revit, now with width 810mm
            FamilyInstance door = null;
            using (Transaction tr = new Transaction(document, "create_door"))
            {
                tr.Start();
                if (!symbol.IsActive)
                {
                    symbol.Activate();
                }
                door = document.Create.NewFamilyInstance(point_3d, symbol, wall, level, Autodesk.Revit.DB.Structure.StructuralType.NonStructural);
                tr.Commit();
            }

            XYZ startPoint = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
            XYZ endPoint = (wall.Location as LocationCurve).Curve.GetEndPoint(1);

            double doorWidth = Mm2foot(405); // half of the door width

            bool isVertical = true;
            if (startPoint.Y == endPoint.Y)
            {
                isVertical = false;
            }

            if (isVertical)
            {
                UV doorStartPoint = new UV(point.U, point.V + doorWidth);
                UV doorEndPoint = new UV(point.U, point.V - doorWidth);
                // check west wall
                UV wallPoint_1 = new UV(doorStartPoint.U - 0.5, doorStartPoint.V);
                UV wallPoint_2 = new UV(doorEndPoint.U - 0.5, doorEndPoint.V);
                Wall westWall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (westWall != null)
                {
                    XYZ wallStartPoint_XYZ = (westWall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wallEndPoint_XYZ = (westWall.Location as LocationCurve).Curve.GetEndPoint(1);
                    UV wallStartPoint;
                    UV wallEndPoint;
                    DeleteWallGivenWall(document, westWall);
                    if (wallStartPoint_XYZ.Y > wallEndPoint_XYZ.Y)
                    {
                        wallStartPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                        wallEndPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                    }
                    else
                    {
                        wallStartPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                        wallEndPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                    }
                    CreateWall(document, wallStartPoint, wallPoint_1);
                    CreateWall(document, wallPoint_2, wallEndPoint);
                }
                // check east wall
                wallPoint_1 = new UV(doorStartPoint.U + 0.5, doorStartPoint.V);
                wallPoint_2 = new UV(doorEndPoint.U + 0.5, doorEndPoint.V);
                Wall eastWall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (eastWall != null)
                {
                    XYZ wallStartPoint_XYZ = (eastWall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wallEndPoint_XYZ = (eastWall.Location as LocationCurve).Curve.GetEndPoint(1);
                    UV wallStartPoint;
                    UV wallEndPoint;
                    DeleteWallGivenWall(document, eastWall);
                    if (wallStartPoint_XYZ.Y > wallEndPoint_XYZ.Y)
                    {
                        wallStartPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                        wallEndPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                    }
                    else
                    {
                        wallStartPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                        wallEndPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                    }
                    CreateWall(document, wallStartPoint, wallPoint_1);
                    CreateWall(document, wallPoint_2, wallEndPoint);
                }
            }
            else // isVertical == false
            {
                UV doorStartPoint = new UV(point.U + doorWidth, point.V);
                UV doorEndPoint = new UV(point.U - doorWidth, point.V);
                // check north wall
                UV wallPoint_1 = new UV(doorStartPoint.U, doorStartPoint.V + 0.5);
                UV wallPoint_2 = new UV(doorEndPoint.U, doorEndPoint.V + 0.5);
                Wall northWall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (northWall != null)
                {
                    XYZ wallStartPoint_XYZ = (northWall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wallEndPoint_XYZ = (northWall.Location as LocationCurve).Curve.GetEndPoint(1);
                    UV wallStartPoint;
                    UV wallEndPoint;
                    DeleteWallGivenWall(document, northWall);
                    if (wallStartPoint_XYZ.X > wallEndPoint_XYZ.X)
                    {
                        wallStartPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                        wallEndPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                    }
                    else
                    {
                        wallStartPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                        wallEndPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                    }
                    CreateWall(document, wallStartPoint, wallPoint_1);
                    CreateWall(document, wallPoint_2, wallEndPoint);
                }
                // check south wall
                wallPoint_1 = new UV(doorStartPoint.U, doorStartPoint.V - 0.5);
                wallPoint_2 = new UV(doorEndPoint.U, doorEndPoint.V - 0.5);
                Wall southWall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (southWall != null)
                {
                    XYZ wallStartPoint_XYZ = (southWall.Location as LocationCurve).Curve.GetEndPoint(0);
                    XYZ wallEndPoint_XYZ = (southWall.Location as LocationCurve).Curve.GetEndPoint(1);
                    UV wallStartPoint;
                    UV wallEndPoint;
                    DeleteWallGivenWall(document, southWall);
                    if (wallStartPoint_XYZ.X > wallEndPoint_XYZ.X)
                    {
                        wallStartPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                        wallEndPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                    }
                    else
                    {
                        wallStartPoint = new UV(wallEndPoint_XYZ.X, wallEndPoint_XYZ.Y);
                        wallEndPoint = new UV(wallStartPoint_XYZ.X, wallStartPoint_XYZ.Y);
                    }
                    CreateWall(document, wallStartPoint, wallPoint_1);
                    CreateWall(document, wallPoint_2, wallEndPoint);
                }
            }

            return door;
        }

        // create a hole on a module with its direction
        public static void CreateHole(Document document, Module module, string direction, string alignment, double offset, double dimension)
        {
            Level level = new FilteredElementCollector(document)
            .OfClass(typeof(Level))
            .WhereElementIsNotElementType()
            .Cast<Level>()
            .FirstOrDefault(x => x.Name == "Level 0");

            offset = Mm2foot(offset);
            dimension = Mm2foot(dimension);
            if (direction == "south")
            {
                Wall wall = module.GetSouthWall();
                UV mid_point = MidPointForWall(wall);
                UV point, start_point, end_point;
                if (alignment == "west")
                {
                    point = module.GetSouthwestPoint();
                    start_point = new UV(point.U + offset, mid_point.V);
                    end_point = new UV(point.U + offset + dimension, mid_point.V);
                }
                else // if (alignment == "east")
                {
                    point = module.GetSoutheastPoint();
                    end_point = new UV(point.U - offset, mid_point.V);
                    start_point = new UV(point.U - offset - dimension, mid_point.V);
                }
                XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                double start_x = Math.Min(wall_start.X, wall_end.X);
                double end_x = Math.Max(wall_start.X, wall_end.X);
                UV wall_start_point = new UV(start_x, wall_start.Y);
                UV wall_end_point = new UV(end_x, wall_end.Y);
                DeleteWallGivenWall(document, wall);
                CreateWall(document, wall_start_point, start_point);
                CreateWall(document, end_point, wall_end_point);

                UV wallPoint_1 = new UV(wall_start_point.U, wall_start_point.V - 0.5);
                UV wallPoint_2 = new UV(wall_end_point.U, wall_end_point.V - 0.5);
                UV start_point_1 = new UV(start_point.U, start_point.V - 0.5);
                UV end_point_1 = new UV(end_point.U, end_point.V - 0.5);
                Wall next_wall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (next_wall != null)
                {
                    DeleteWallGivenWall(document, next_wall);
                    CreateWall(document, wallPoint_1, start_point_1);
                    CreateWall(document, end_point_1, wallPoint_2);
                }
            }
            else if (direction == "north")
            {
                Wall wall = module.GetNorthWall();
                UV mid_point = MidPointForWall(wall);
                UV point, start_point, end_point;
                if (alignment == "west")
                {
                    point = module.GetNorthwestPoint();
                    start_point = new UV(point.U + offset, mid_point.V);
                    end_point = new UV(point.U + offset + dimension, mid_point.V);
                }
                else // if (alignment == "east")
                {
                    point = module.GetNortheastPoint();
                    end_point = new UV(point.U - offset, mid_point.V);
                    start_point = new UV(point.U - offset - dimension, mid_point.V);
                }
                XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                double start_x = Math.Min(wall_start.X, wall_end.X);
                double end_x = Math.Max(wall_start.X, wall_end.X);
                UV wall_start_point = new UV(start_x, wall_start.Y);
                UV wall_end_point = new UV(end_x, wall_end.Y);
                DeleteWallGivenWall(document, wall);
                CreateWall(document, wall_start_point, start_point);
                CreateWall(document, end_point, wall_end_point);

                UV wallPoint_1 = new UV(wall_start_point.U, wall_start_point.V + 0.5);
                UV wallPoint_2 = new UV(wall_end_point.U, wall_end_point.V + 0.5);
                UV start_point_1 = new UV(start_point.U, start_point.V + 0.5);
                UV end_point_1 = new UV(end_point.U, end_point.V + 0.5);
                Wall next_wall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (next_wall != null)
                {
                    DeleteWallGivenWall(document, next_wall);
                    CreateWall(document, wallPoint_1, start_point_1);
                    CreateWall(document, end_point_1, wallPoint_2);
                }
            }
            else if (direction == "east")
            {
                Wall wall = module.GetEastWall();
                UV mid_point = MidPointForWall(wall);
                UV point, start_point, end_point;
                if (alignment == "north")
                {
                    point = module.GetNortheastPoint();
                    start_point = new UV(mid_point.U, point.V - offset - dimension);
                    end_point = new UV(mid_point.U, point.V - offset);
                }
                else // if (alignment == "south")
                {
                    point = module.GetSoutheastPoint();
                    start_point = new UV(mid_point.U, point.V + offset);
                    end_point = new UV(mid_point.U, point.V + offset + dimension);
                }
                XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                double start_y = Math.Min(wall_start.Y, wall_end.Y);
                double end_y = Math.Max(wall_start.Y, wall_end.Y);
                UV wall_start_point = new UV(wall_start.X, start_y);
                UV wall_end_point = new UV(wall_end.X, end_y);
                DeleteWallGivenWall(document, wall);
                CreateWall(document, wall_start_point, start_point);
                CreateWall(document, end_point, wall_end_point);

                UV wallPoint_1 = new UV(wall_start_point.U + 0.5, wall_start_point.V);
                UV wallPoint_2 = new UV(wall_end_point.U + 0.5, wall_end_point.V);
                UV start_point_1 = new UV(start_point.U + 0.5, start_point.V);
                UV end_point_1 = new UV(end_point.U + 0.5, end_point.V);
                Wall next_wall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (next_wall != null)
                {
                    DeleteWallGivenWall(document, next_wall);
                    CreateWall(document, wallPoint_1, start_point_1);
                    CreateWall(document, end_point_1, wallPoint_2);
                }
            }
            else // if (direction == "west")
            {
                Wall wall = module.GetWestWall();
                UV mid_point = MidPointForWall(wall);
                UV point, start_point, end_point;
                if (alignment == "north")
                {
                    point = module.GetNorthwestPoint();
                    start_point = new UV(mid_point.U, point.V - offset - dimension);
                    end_point = new UV(mid_point.U, point.V - offset);
                }
                else // if (alignment == "south")
                {
                    point = module.GetSouthwestPoint();
                    start_point = new UV(mid_point.U, point.V + offset);
                    end_point = new UV(mid_point.U, point.V + offset + dimension);
                }
                XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                double start_y = Math.Min(wall_start.Y, wall_end.Y);
                double end_y = Math.Max(wall_start.Y, wall_end.Y);
                UV wall_start_point = new UV(wall_start.X, start_y);
                UV wall_end_point = new UV(wall_end.X, end_y);
                DeleteWallGivenWall(document, wall);
                CreateWall(document, wall_start_point, start_point);
                CreateWall(document, end_point, wall_end_point);

                UV wallPoint_1 = new UV(wall_start_point.U - 0.5, wall_start_point.V);
                UV wallPoint_2 = new UV(wall_end_point.U - 0.5, wall_end_point.V);
                UV start_point_1 = new UV(start_point.U - 0.5, start_point.V);
                UV end_point_1 = new UV(end_point.U - 0.5, end_point.V);
                Wall next_wall = GetWallByTwoPoints(document, wallPoint_1, wallPoint_2);
                if (next_wall != null)
                {
                    DeleteWallGivenWall(document, next_wall);
                    CreateWall(document, wallPoint_1, start_point_1);
                    CreateWall(document, end_point_1, wallPoint_2);
                }
            }
        }

        // get the wall based on two points
        public static Wall GetWallByTwoPoints(Document document, UV point_1, UV point_2)
        {
            List<Wall> walls = GetAllWallsByTwoPoints(document, point_1, point_2);
            double max_value;
            double min_value;
            if (point_1.U == point_2.U)
            {
                max_value = Math.Max(point_1.V, point_2.V);
                min_value = Math.Min(point_1.V, point_2.V);

            }
            else if (point_1.V == point_2.V)
            {
                max_value = Math.Max(point_1.U, point_2.U);
                min_value = Math.Min(point_1.U, point_2.U);
            }
            else
            {
                return null;
            }
            foreach (Wall wall in walls)
            {
                XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                double wall_max_value;
                double wall_min_value;
                if (point_1.U == point_2.U)
                {
                    wall_max_value = Math.Max(wall_start.Y, wall_end.Y);
                    wall_min_value = Math.Min(wall_start.Y, wall_end.Y);
                }
                else if (point_1.V == point_2.V)
                {
                    wall_max_value = Math.Max(wall_start.X, wall_end.X);
                    wall_min_value = Math.Min(wall_start.X, wall_end.X);
                }
                else
                {
                    return null;
                }
                if (wall_min_value <= min_value && wall_max_value >= max_value)
                {
                    return wall;
                }
            }
            return null;
        }

        // remove all short walls between two points
        public static void DeletAllShortWallGivenPoints(Document document, UV point_1, UV point_2)
        {
            List<Wall> walls = GetAllWallsByTwoPoints(document, point_1, point_2);
            double max_value;
            double min_value;
            if (point_1.U == point_2.U)
            {
                max_value = Math.Max(point_1.V, point_2.V);
                min_value = Math.Min(point_1.V, point_2.V);

            }
            else if (point_1.V == point_2.V)
            {
                max_value = Math.Max(point_1.U, point_2.U);
                min_value = Math.Min(point_1.U, point_2.U);
            }
            else
            {
                return;
            }
            foreach (Wall wall in walls)
            {
                XYZ wall_start = (wall.Location as LocationCurve).Curve.GetEndPoint(0);
                XYZ wall_end = (wall.Location as LocationCurve).Curve.GetEndPoint(1);
                double wall_max_value;
                double wall_min_value;
                if (point_1.U == point_2.U)
                {
                    wall_max_value = Math.Max(wall_start.Y, wall_end.Y);
                    wall_min_value = Math.Min(wall_start.Y, wall_end.Y);
                }
                else if (point_1.V == point_2.V)
                {
                    wall_max_value = Math.Max(wall_start.X, wall_end.X);
                    wall_min_value = Math.Min(wall_start.X, wall_end.X);
                }
                else
                {
                    continue;
                }
                if (wall_min_value > min_value && wall_max_value < max_value)
                {
                    DeleteWallGivenWall(document, wall);
                }
                else if (wall_min_value == min_value && wall_max_value < max_value)
                {
                    DeleteWallGivenWall(document, wall);
                }
                else if (wall_min_value > min_value && wall_max_value == max_value)
                {
                    DeleteWallGivenWall(document, wall);
                }
                else
                {
                    continue;
                }
            }
        }

        // get all the walls based on two points
        public static List<Wall> GetAllWallsByTwoPoints(Document document, UV point_1, UV point_2)
        {
            if (point_1.U == point_2.U)
            {
                if (Math.Abs(point_1.V - point_2.V) <= 0.001)
                {
                    return new List<Wall>();
                }
            }
            else if (point_1.V == point_2.V)
            {
                if (Math.Abs(point_1.U - point_2.U) <= 0.001)
                {
                    return new List<Wall>();
                }
            }
            Curve curve = Line.CreateBound(new XYZ(point_1.U, point_1.V, 0), new XYZ(point_2.U, point_2.V, 0));
            List<Wall> walls = new FilteredElementCollector(document)
                .OfClass(typeof(Wall))
                .WhereElementIsNotElementType()
                .Cast<Wall>()
                .ToList();
            List<Wall> selected_walls = new List<Wall>();
            foreach (Wall wall in walls)
            {
                Curve wall_curve = (wall.Location as LocationCurve).Curve;
                string results = curve.Intersect(wall_curve).ToString();
                if (results == "Equal" || results == "Subset")
                {
                    selected_walls.Add(wall);
                }
            }
            return selected_walls;
        }

        // determine whether a point is inside any wall
        public static bool PointInWall(Document document, UV point)
        {
            XYZ point_3d = new XYZ(point.U, point.V, 0);
            List<Wall> walls = new FilteredElementCollector(document)
                .OfClass(typeof(Wall))
                .WhereElementIsNotElementType()
                .Cast<Wall>()
                .ToList();
            
            foreach (Wall wall in walls)
            {
                Curve wall_curve = (wall.Location as LocationCurve).Curve;
                if (wall_curve.Distance(point_3d) < 0.001)
                {
                    return true;
                }
            }
            return false;
        }

        // determine whether a point is inside one wall
        public static bool PointInOneWall(UV point, Wall wall)
        {
            XYZ point_3d = new XYZ(point.U, point.V, 0);
            Curve wall_curve = (wall.Location as LocationCurve).Curve;
            if (wall_curve.Distance(point_3d) < 0.001)
            {
                return true;
            }
            return false;
        }

        public static bool PointInRectangle(UV point, UV point_1, UV point_2, UV point_3, UV point_4)
        {
            double x = point.U;
            double y = point.V;
            double x1 = point_1.U;
            double y1 = point_1.V;
            double x2 = point_2.U;
            double y2 = point_2.V;
            double x3 = point_3.U;
            double y3 = point_3.V;
            double x4 = point_4.U;
            double y4 = point_4.V;
            if (x >= x1 && x <= x2 && y >= y1 && y <= y4)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        // find next point in detecting the contour
        public static UV FindNext(UV choice, List<UV> vertices)
        {
            bool found = false;
            UV nextChoice = null;
            int direction = 0;

            while (!found)
            {
                List<UV> sameLine;
                switch (direction)
                {
                    case 0:
                        sameLine = vertices.Where(v => v.U == choice.U && v.V > choice.V).ToList();
                        if (sameLine.Any())
                        {
                            nextChoice = sameLine.OrderBy(v => Math.Abs(v.V - choice.V)).First();
                            found = true;
                            return nextChoice;
                        }
                        break;

                    case 1:
                        sameLine = vertices.Where(v => v.V == choice.V && v.U > choice.U).ToList();
                        if (sameLine.Any())
                        {
                            nextChoice = sameLine.OrderBy(v => Math.Abs(v.U - choice.U)).First();
                            found = true;
                            return nextChoice;
                        }
                        break;

                    case 2:
                        sameLine = vertices.Where(v => v.U == choice.U && v.V < choice.V).ToList();
                        if (sameLine.Any())
                        {
                            nextChoice = sameLine.OrderBy(v => Math.Abs(v.V - choice.V)).First();
                            found = true;
                            return nextChoice;
                        }
                        break;

                    case 3:
                        sameLine = vertices.Where(v => v.V == choice.V && v.U < choice.U).ToList();
                        if (sameLine.Any())
                        {
                            nextChoice = sameLine.OrderBy(v => Math.Abs(v.U - choice.U)).First();
                            found = true;
                            return nextChoice;
                        }
                        break;
                }

                if (!found)
                {
                    direction = (direction + 1) % 4;
                }
            }

            return nextChoice;
        }

        // get the vertices in clockwise order
        public static List<UV> Clockwise(List<UV> vertices)
        {
            List<UV> clockwiseVertices = new List<UV>();

            vertices.Sort((a, b) => a.U != b.U ? a.U.CompareTo(b.U) : a.V.CompareTo(b.V));

            UV choice = vertices[0];
            clockwiseVertices.Add(choice);
            vertices.RemoveAt(0);

            while (vertices.Count != 1)
            {
                UV nextChoice = FindNext(choice, vertices);
                clockwiseVertices.Add(nextChoice);
                vertices.Remove(nextChoice);
                choice = nextChoice;
            }

            clockwiseVertices.Add(vertices[0]);
            clockwiseVertices.Add(clockwiseVertices[0]);

            return clockwiseVertices;
        }

        // remove points that are on a line
        public static List<UV> RemoveCollinearPoints(List<UV> vertices)
        {
            List<UV> simplifiedVertices = new List<UV>();
            int n = vertices.Count;

            for (int i = 0; i < n; i++)
            {
                UV prev = vertices[(i - 1 + n) % n];
                UV curr = vertices[i];
                UV next = vertices[(i + 1) % n];

                double xPrev = prev.U;
                double yPrev = prev.V;
                double x = curr.U;
                double y = curr.V;
                double xNext = next.U;
                double yNext = next.V;

                // Check if the three points are collinear
                if ((x - xPrev) * (yNext - y) != (y - yPrev) * (xNext - x))
                {
                    simplifiedVertices.Add(new UV(x, y));
                }
            }

            return simplifiedVertices;
        }

        // determine whether is a concave
        public static bool IsConcave(UV prev, UV curr, UV next)
        {
            UV vector1 = new UV(curr.U - prev.U, curr.V - prev.V);
            UV vector2 = new UV(next.U - curr.U, next.V - curr.V);

            double crossProduct = vector1.U * vector2.V - vector1.V * vector2.U;
            return crossProduct > 0;
        }

        // get the points for walls
        public static List<UV> GetWallPoints(List<UV> points, double distance=0.25)
        {
            points.RemoveAt(points.Count - 1);

            points = RemoveCollinearPoints(points);

            List<UV> new_points = new List<UV>();
            int n = points.Count;

            for (int i = 0; i < n; i++)
            {
                UV cur_point = points[i];
                UV prev_point = points[i == 0 ? n - 1 : i - 1];
                UV next_point = points[(i + 1) % n];

                double x = cur_point.U;
                double y = cur_point.V;
                double xPrev = prev_point.U;
                double yPrev = prev_point.V;
                double xNext = next_point.U;
                double yNext = next_point.V;

                bool concave = false;
                if (IsConcave(prev_point, cur_point, next_point))
                {
                    concave = true;
                }

                double dx = 0, dy = 0;
                if (xPrev == x)
                {
                    dy = y < yPrev ? distance : -distance;
                }
                else
                {
                    dx = x < xPrev ? distance : -distance;
                }

                if (xNext == x)
                {
                    dy += y < yNext ? distance : -distance;
                }
                else
                {
                    dx += x < xNext ? distance : -distance;
                }

                if (concave)
                {
                    dx = dx * -1;
                    dy = dy * -1;
                }

                double newX = x + dx;
                double newY = y + dy;
                new_points.Add(new UV(newX, newY));
            }

            new_points.Add(new_points[0]);
            return new_points;
        }

        // delete non-parallel points
        public static List<UV> RemoveNonParallelPoints(List<UV> points)
        {
            List<UV> new_points = new List<UV>();
            int n = points.Count;

            for (int i = 0; i < n; i++)
            {
                UV cur_point = points[i];
                UV prev_point = points[i == 0 ? n - 1 : i - 1];
                UV next_point = points[(i + 1) % n];

                double x = cur_point.U;
                double y = cur_point.V;
                double xPrev = prev_point.U;
                double yPrev = prev_point.V;
                double xNext = next_point.U;
                double yNext = next_point.V;

                if ((xPrev == x || xNext == x) || (yPrev == y || yNext == y))
                {
                    new_points.Add(new UV(x, y));
                }
            }

            return new_points;
        }

        // merge modules, i.e., delete internal wall and create connective wall
        public static void MergeModules(Document document, List<Module> modules)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            List<UV> points = new List<UV>();
            foreach (Module module in modules)
            {
                foreach (UV point in module.GetBoundaryPoints())
                {
                    bool inside = false;
                    foreach(UV pp in points)
                    {
                        if (pp.U == point.U && pp.V == point.V)
                        {
                            inside = true;
                            break;
                        }
                    }
                    if (!inside)
                    {
                        points.Add(point);
                    }
                }
                Wall eastWall = module.GetEastWall();
                Wall westWall = module.GetWestWall();
                Wall northWall = module.GetNorthWall();
                Wall southWall = module.GetSouthWall();
                DeleteWallGivenWall(document, eastWall);
                DeleteWallGivenWall(document, westWall);
                DeleteWallGivenWall(document, northWall);
                DeleteWallGivenWall(document, southWall);
            }
            points = Clockwise(points);
            points = GetWallPoints(points);
            points = RemoveNonParallelPoints(points);
            for (int i = 0; i < points.Count - 1; i++)
            {
                CreateWall(document, points[i], points[(i + 1) % points.Count]);
            }
        }

        // split module into two modules
        public static List<Module> SplitModule(Document document, Module module, string direction, double ratio)
        {
            UV southeast_point = module.GetSoutheastPoint();
            UV southwest_point = module.GetSouthwestPoint();
            UV northeast_point = module.GetNortheastPoint();
            UV northwest_point = module.GetNorthwestPoint();
            if (direction == "north-south")
            {
                double offset = module.GetLength() * ratio;
                UV new_point_1 = new UV(northwest_point.U + offset + 0.25, northwest_point.V);
                UV new_point_2 = new UV(southwest_point.U + offset + 0.25, southwest_point.V);
                UV new_point_3 = new UV(northwest_point.U + offset - 0.25, northwest_point.V);
                UV new_point_4 = new UV(southwest_point.U + offset - 0.25, southwest_point.V);
                Module module_1 = new Module(document, module.GetName() + "_1", northwest_point, new_point_1, new_point_2, southwest_point, "foot", true);
                Module module_2 = new Module(document, module.GetName() + "_2", new_point_3, northeast_point, southeast_point, new_point_4, "foot", true);
                return new List<Module>() { module_1, module_2 };
            }
            else if (direction == "west-east")
            {
                double offset = module.GetWidth() * ratio;
                UV new_point_1 = new UV(northwest_point.U, northwest_point.V - offset - 0.25);
                UV new_point_2 = new UV(northeast_point.U, northeast_point.V - offset - 0.25);
                UV new_point_3 = new UV(northwest_point.U, northwest_point.V - offset + 0.25);
                UV new_point_4 = new UV(northeast_point.U, northeast_point.V - offset + 0.25);
                Module module_1 = new Module(document, module.GetName() + "_1", northwest_point, northeast_point, new_point_2, new_point_1, "foot", true);
                Module module_2 = new Module(document, module.GetName() + "_2", new_point_3, new_point_4, southeast_point, southwest_point, "foot", true);
                return new List<Module>() { module_1, module_2 };
            }
            else
            {
                return null;
            }
        }
    }
}
