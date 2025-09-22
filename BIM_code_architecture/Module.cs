using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace NL2CMBL
{
    internal class Module
    {
        Document document;
        List<UV> boundary_points;
        Level level;
        string name;

        // constructor of Module class given four boundary points
        public Module(Document document, string name, UV point_1, UV point_2, UV point_3, UV point_4, string metric="mm", bool floor_free=false)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            UV b_point_1, b_point_2, b_point_3, b_point_4;

            if (metric == "mm")
            {
                b_point_1 = new UV(Utils.Mm2foot(point_1.U), Utils.Mm2foot(point_1.V));
                b_point_2 = new UV(Utils.Mm2foot(point_2.U), Utils.Mm2foot(point_2.V));
                b_point_3 = new UV(Utils.Mm2foot(point_3.U), Utils.Mm2foot(point_3.V));
                b_point_4 = new UV(Utils.Mm2foot(point_4.U), Utils.Mm2foot(point_4.V));

                double min_x = Math.Min(b_point_1.U, Math.Min(b_point_2.U, Math.Min(b_point_3.U, b_point_4.U))) + 0.25;
                double max_x = Math.Max(b_point_1.U, Math.Max(b_point_2.U, Math.Max(b_point_3.U, b_point_4.U))) - 0.25;
                double min_y = Math.Min(b_point_1.V, Math.Min(b_point_2.V, Math.Min(b_point_3.V, b_point_4.V))) + 0.25;
                double max_y = Math.Max(b_point_1.V, Math.Max(b_point_2.V, Math.Max(b_point_3.V, b_point_4.V))) - 0.25;

                point_1 = new UV(min_x, min_y);
                point_2 = new UV(max_x, min_y);
                point_3 = new UV(max_x, max_y);
                point_4 = new UV(min_x, max_y);
            }
            else // metric == "foot"
            {
                b_point_1 = point_1;
                b_point_2 = point_2;
                b_point_3 = point_3;
                b_point_4 = point_4;

                double min_x = Math.Min(b_point_1.U, Math.Min(b_point_2.U, Math.Min(b_point_3.U, b_point_4.U))) + 0.25;
                double max_x = Math.Max(b_point_1.U, Math.Max(b_point_2.U, Math.Max(b_point_3.U, b_point_4.U))) - 0.25;
                double min_y = Math.Min(b_point_1.V, Math.Min(b_point_2.V, Math.Min(b_point_3.V, b_point_4.V))) + 0.25;
                double max_y = Math.Max(b_point_1.V, Math.Max(b_point_2.V, Math.Max(b_point_3.V, b_point_4.V))) - 0.25;

                point_1 = new UV(min_x, min_y);
                point_2 = new UV(max_x, min_y);
                point_3 = new UV(max_x, max_y);
                point_4 = new UV(min_x, max_y);
            }

            this.document = document;
            this.boundary_points = new List<UV>
            {
                b_point_1,
                b_point_2,
                b_point_3,
                b_point_4
            };
            this.level = level;
            this.name = name;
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
            if (!floor_free)
            {
                Floor floor = Utils.CreateFloor(document, b_point_1, b_point_2, b_point_3, b_point_4);
            }
        }

        // constructor of Module class given the left-bottom point and its length an width
        public Module(Document document, string name, UV point, double length, double width)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            UV b_point_1, b_point_2, b_point_3, b_point_4;

            b_point_1 = new UV(Utils.Mm2foot(point.U), Utils.Mm2foot(point.V));
            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);

            b_point_2 = new UV(b_point_1.U + length, b_point_1.V);
            b_point_3 = new UV(b_point_1.U + length, b_point_1.V + width);
            b_point_4 = new UV(b_point_1.U, b_point_1.V + width);

            double min_x = Math.Min(b_point_1.U, Math.Min(b_point_2.U, Math.Min(b_point_3.U, b_point_4.U))) + 0.25;
            double max_x = Math.Max(b_point_1.U, Math.Max(b_point_2.U, Math.Max(b_point_3.U, b_point_4.U))) - 0.25;
            double min_y = Math.Min(b_point_1.V, Math.Min(b_point_2.V, Math.Min(b_point_3.V, b_point_4.V))) + 0.25;
            double max_y = Math.Max(b_point_1.V, Math.Max(b_point_2.V, Math.Max(b_point_3.V, b_point_4.V))) - 0.25;

            UV point_1 = new UV(min_x, min_y);
            UV point_2 = new UV(max_x, min_y);
            UV point_3 = new UV(max_x, max_y);
            UV point_4 = new UV(min_x, max_y);

            this.document = document;
            this.boundary_points = new List<UV>
            {
                b_point_1,
                b_point_2,
                b_point_3,
                b_point_4
            };
            this.level = level;
            this.name = name;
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
            Floor floor = Utils.CreateFloor(document, b_point_1, b_point_2, b_point_3, b_point_4);
        }

        // constructor of Module class given a reference module
        public Module(Document document, string name, Module module, string direction, double length, double width, string alignment = "none", string offset_direction = "none", double offset=0)
        {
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
                UV point_west = module.GetNorthwestPoint();
                UV point_east = module.GetNortheastPoint();
                point_west = new UV(point_west.U + offset, point_west.V);
                point_east = new UV(point_east.U + offset, point_east.V);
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
                UV point_west = module.GetSouthwestPoint();
                UV point_east = module.GetSoutheastPoint();
                point_west = new UV(point_west.U + offset, point_west.V);
                point_east = new UV(point_east.U + offset, point_east.V);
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
                UV point_south = module.GetSouthwestPoint();
                UV point_north = module.GetNorthwestPoint();
                point_south = new UV(point_south.U, point_south.V + offset);
                point_north = new UV(point_north.U, point_north.V + offset);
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
            else{ // direction == "east"
                UV point_south = module.GetSoutheastPoint();
                UV point_north = module.GetNortheastPoint();
                point_south = new UV(point_south.U, point_south.V + offset);
                point_north = new UV(point_north.U, point_north.V + offset);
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
            this.boundary_points = new List<UV>
            {
                b_point_1,
                b_point_2,
                b_point_3,
                b_point_4
            };
            this.level = module.GetLevel();
            this.name = name;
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
           
            Floor floor = Utils.CreateFloor(document, b_point_1, b_point_2, b_point_3, b_point_4);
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

        // get the southeast point of the module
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

        // get the southwest point of the module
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

        // get the northwest point of the module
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

        // get the northeast point of the module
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
            UV point_1 = GetNortheastPoint();
            point_1 = new UV(point_1.U - 0.25, point_1.V - 0.25);
            UV point_2 = GetSoutheastPoint();
            point_2 = new UV(point_2.U - 0.25, point_2.V + 0.25);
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

        // create a new module to the south of the current module (deprecated)
        // width is the dimension of the module from the north-south direction, length is the dimension of the module from the east-west direction
        // alignment has two options 'west' and 'east', indicating whether the new module is aligned west or east of the current module
        // offset measure the distance from the west to east direction
        public Module CreateModuleToSouth(double length, double width, string alignment, double offset, string name)
        {
            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);
            offset = Utils.Mm2foot(offset);

            UV point_west = GetSouthwestPoint();
            UV point_east = GetSoutheastPoint();
            point_west = new UV(point_west.U + offset, point_west.V);
            point_east = new UV(point_east.U + offset, point_east.V);
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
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
            return new Module(this.document, name, point_1, point_2, point_3, point_4, "foot");
        }

        // create a new module to the north of the current module (deprecated)
        // width is the dimension of the module from the north-south direction, length is the dimension of the module from the east-west direction
        // alignment has two options 'west' and 'east', indicating whether the new module is aligned west or east of the current module
        // offset measure the distance from the west to east direction
        public Module CreateModuleToNorth(double length, double width, string alignment, double offset, string name)
        {
            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);
            offset = Utils.Mm2foot(offset);

            UV point_west = GetNorthwestPoint();
            UV point_east = GetNortheastPoint();
            point_west = new UV(point_west.U + offset, point_west.V);
            point_east = new UV(point_east.U + offset, point_east.V);
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
            if (alignment == "west")
            {
                point_1 = new UV(point_west.U, point_west.V);
                point_2 = new UV(point_west.U + length, point_west.V);
                point_3 = new UV(point_west.U + length, point_west.V + width);
                point_4 = new UV(point_west.U, point_west.V + width);
            }
            else // alignment == "east"
            {
                point_1 = new UV(point_east.U, point_east.V);
                point_2 = new UV(point_east.U - length, point_east.V);
                point_3 = new UV(point_east.U, point_east.V + width);
                point_4 = new UV(point_east.U - length, point_east.V + width);
            }
            return new Module(this.document, name, point_1, point_2, point_3, point_4 , "foot");
        }

        // create a new module to the east of the current module (deprecated)
        // width is the dimension of the module from the north-south direction, length is the dimension of the module from the east-west direction
        // alignment has two options 'south' and 'north', indicating whether the new module is aligned south or north of the current module
        // offset measure the distance from the south to north direction
        public Module CreateModuleToEast(double length, double width, string alignment, double offset, string name)
        {
            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);
            offset = Utils.Mm2foot(offset);

            UV point_south = GetSoutheastPoint();
            UV point_north = GetNortheastPoint();
            point_south = new UV(point_south.U, point_south.V + offset);
            point_north = new UV(point_north.U, point_north.V + offset);
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
            if (alignment == "south")
            {
                point_1 = new UV(point_south.U, point_south.V);
                point_2 = new UV(point_south.U + length, point_south.V);
                point_3 = new UV(point_south.U + length, point_south.V + width);
                point_4 = new UV(point_south.U, point_south.V + width);
            }
            else // alignment == "north"
            {
                point_1 = new UV(point_north.U, point_north.V);
                point_2 = new UV(point_north.U + length, point_north.V);
                point_3 = new UV(point_north.U + length, point_north.V - width);
                point_4 = new UV(point_north.U, point_north.V - width);
            }
            return new Module(this.document, name, point_1, point_2, point_3, point_4, "foot");
        }

        // create a new module to the west of the current module (deprecated)
        // width is the dimension of the module from the north-south direction, length is the dimension of the module from the east-west direction
        // alignment has two options 'south' and 'north', indicating whether the new module is aligned south or north of the current module
        // offset measure the distance from the south to north direction
        public Module CreateModuleToWest(double length, double width, string alignment, double offset, string name)
        {
            length = Utils.Mm2foot(length);
            width = Utils.Mm2foot(width);
            offset = Utils.Mm2foot(offset);

            UV point_south = GetSouthwestPoint();
            UV point_north = GetNorthwestPoint();
            point_south = new UV(point_south.U, point_south.V + offset);
            point_north = new UV(point_north.U, point_north.V + offset);
            UV point_1;
            UV point_2;
            UV point_3;
            UV point_4;
            if (alignment == "south")
            {
                point_1 = new UV(point_south.U, point_south.V);
                point_2 = new UV(point_south.U - length, point_south.V);
                point_3 = new UV(point_south.U - length, point_south.V + width);
                point_4 = new UV(point_south.U, point_south.V + width);
            }
            else // alignment == "north"
            {
                point_1 = new UV(point_north.U, point_north.V);
                point_2 = new UV(point_north.U, point_north.V - width);
                point_3 = new UV(point_north.U + length, point_north.V - width);
                point_4 = new UV(point_north.U + length, point_north.V);
            }
            return new Module(this.document, name, point_1, point_2, point_3, point_4, "foot");
        }
    }
}
