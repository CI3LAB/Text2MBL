using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NL2CMBL
{
    internal class Unit
    {
        Document document;
        List<UV> boundary_points;
        List<Module> modules;
        List<Room> rooms;
        Level level;
        string name;

        // constructor of Dwelling class given all modules
        public Unit(Document document, string name, List<Module> modules)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            this.document = document;
            this.modules = modules;
            this.level = level;
            this.name = name;
            this.rooms = new List<Room>();
            this.boundary_points = new List<UV>();
            foreach (Module module in modules)
            {
                foreach (UV point in module.GetBoundaryPoints())
                {
                    this.boundary_points.Add(point);
                }
            }
        }

        // constructor of Dwelling class given all points and modules
        public Unit(Document document, string name, List<UV> points, List<Module> modules)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            this.document = document;
            this.boundary_points = points;
            this.modules = modules;
            this.level = level;
            this.name = name;
            this.rooms = new List<Room>();
        }

        // constructor of Dwelling class given modules, direction, and length
        public Unit(Document document, string name, List<Module> modules, string direction, List<double> dimensions)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == "Level 0");

            this.document = document;
            this.level = level;
            this.name = name;
            this.rooms = new List<Room>();
            this.modules = modules;
            this.boundary_points = new List<UV>();

            int n = modules.Count;

            for (int i=0; i<n; i++)
            {
                Module module = modules[i];
                double dimension = dimensions[i];
                dimension = Utils.Mm2foot(dimension);
                if (direction == "north")
                {
                    UV point_1 = module.GetNorthwestPoint();
                    UV point_2 = module.GetNortheastPoint();
                    UV point_3 = new UV(point_2.U, point_2.V - dimension);
                    UV point_4 = new UV(point_1.U, point_1.V - dimension);

                    UV point_3_wall = new UV(point_3.U, point_3.V + 0.25);
                    UV point_4_wall = new UV(point_4.U, point_4.V + 0.25);
                    Wall wall = Utils.GetWallByTwoPoints(document, point_3_wall, point_4_wall);
                    if (wall == null)
                    {
                        wall = Utils.CreateWall(this.document, point_3_wall, point_4_wall);
                    }

                    this.boundary_points.Add(point_1);
                    this.boundary_points.Add(point_2);
                    this.boundary_points.Add(point_3);
                    this.boundary_points.Add(point_4);
                }
                if (direction == "south")
                {
                    UV point_1 = module.GetSouthwestPoint();
                    UV point_2 = module.GetSoutheastPoint();
                    UV point_3 = new UV(point_2.U, point_2.V + dimension);
                    UV point_4 = new UV(point_1.U, point_1.V + dimension);

                    UV point_3_wall = new UV(point_3.U, point_3.V - 0.25);
                    UV point_4_wall = new UV(point_4.U, point_4.V - 0.25);
                    Wall wall = Utils.GetWallByTwoPoints(document, point_3_wall, point_4_wall);
                    if (wall == null)
                    {
                        wall = Utils.CreateWall(this.document, point_3_wall, point_4_wall);
                    }

                    this.boundary_points.Add(point_1);
                    this.boundary_points.Add(point_2);
                    this.boundary_points.Add(point_3);
                    this.boundary_points.Add(point_4);
                }
                if (direction == "east")
                {
                    UV point_1 = module.GetSoutheastPoint();
                    UV point_2 = module.GetNortheastPoint();
                    UV point_3 = new UV(point_2.U - dimension, point_2.V);
                    UV point_4 = new UV(point_1.U - dimension, point_1.V);

                    UV point_3_wall = new UV(point_3.U + 0.25, point_3.V);
                    UV point_4_wall = new UV(point_4.U + 0.25, point_4.V);
                    Wall wall = Utils.GetWallByTwoPoints(document, point_3_wall, point_4_wall);
                    if (wall == null)
                    {
                        wall = Utils.CreateWall(this.document, point_3_wall, point_4_wall);
                    }

                    this.boundary_points.Add(point_1);
                    this.boundary_points.Add(point_2);
                    this.boundary_points.Add(point_3);
                    this.boundary_points.Add(point_4);
                }
                if (direction == "west")
                {
                    UV point_1 = module.GetNorthwestPoint();
                    UV point_2 = module.GetSouthwestPoint();
                    UV point_3 = new UV(point_2.U + dimension, point_2.V);
                    UV point_4 = new UV(point_1.U + dimension, point_1.V);

                    UV point_3_wall = new UV(point_3.U - 0.25, point_3.V);
                    UV point_4_wall = new UV(point_4.U - 0.25, point_4.V);
                    Wall wall = Utils.GetWallByTwoPoints(document, point_3_wall, point_4_wall);
                    if (wall == null)
                    {
                        wall = Utils.CreateWall(this.document, point_3_wall, point_4_wall);
                    }

                    this.boundary_points.Add(point_1);
                    this.boundary_points.Add(point_2);
                    this.boundary_points.Add(point_3);
                    this.boundary_points.Add(point_4);
                }
            }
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

        // get points of the dwelling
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

        // get modules of the dwelling
        public List<Module> GetModules()
        {
            return this.modules;
        }

        // get rooms of the dwelling
        public List<Room> GetRooms()
        {
            return this.rooms;
        }

        // add room
        public void AddRoom(Room room)
        {
            this.rooms.Add(room);
        }

        // get the southeast point of the module with priority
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
    }
}
