using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Builds each place in grey boxes, once. In a scene that exists only missing spots are added, so it can be changed by hand.
    /// To build one again, delete its scene and run Game > Set Up Project.
    /// </summary>
    internal static class GreyPlaces
    {
        private const string SpotList = "Assets/Data/Content/spots.json";

        /// <summary>Makes what is missing, checks that one can walk between all spots, and writes their names to spots.json for the check tool.</summary>
        public static void MakeMissing()
        {
            Directory.CreateDirectory(PlaceLoader.Folder);
            var spots = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            void Place(string id, Action<PlaceView> build, Action<PlaceView> addSpots) => spots[id] = Make(id, build, addSpots);

            Place("upper_floor", UpperFloor, view =>
            {
                Spot(view, "stairs", 2.3f);
                Door(view, "stairs_down", new Vector2(-2.4f, -1.66f), new Vector2(0.9f, 0.62f));
                Spot(view, "corridor", 10.8f);
                Spot(view, "linen", 9.25f);
                Spot(view, "botkin_door", 12.9f);
                Spot(view, "lamp_window", 15.3f);
                Spot(view, "dining_table", 22.6f, -2.9f);
                Spot(view, "window", 33.7f);
                Spot(view, "dining_chair", 21.4f, 0);
            });
            Place("guardroom", Guardroom, view =>
            {
                SideDoor(view, "stairs", 0.9f, 1);
                Spot(view, "table", 4.6f);
                Spot(view, "near_table", 6.9f);
                Spot(view, "stove", 9.6f);
                Spot(view, "far_table", 12.4f);
                Spot(view, "bunk", 15.2f);
                SideDoor(view, "back_door", 18.1f, -1);
            });
            Place("yard", Yard, view =>
            {
                SideDoor(view, "back_door", 0.9f, 1);
                Spot(view, "bench", 7.5f);
                Spot(view, "washtub", 12.5f);
                Spot(view, "woodpile", 18.6f);
                SideDoor(view, "gate", 25.5f, -1);
            });
            Place("street", Street, view =>
            {
                FrontDoor(view, "house_gate", 3);
                FrontDoor(view, "fence_corner", 8);
                FrontDoor(view, "popov_door", 13);
                Spot(view, "hotel_door", 19);
                Spot(view, "crowd", 24.5f);
                FrontDoor(view, "shop_door", 30);
                Spot(view, "market", 36);
                Spot(view, "pump", 41.5f);
                FrontDoor(view, "gorin_door", 46);
                FrontDoor(view, "agafya_door", 49.5f);
                SideDoor(view, "convent_road", 56.5f, -1);
            });
            Place("home", Home, view =>
            {
                SideDoor(view, "door", 0.6f, 1);
                Spot(view, "window", 2.9f);
                Spot(view, "bed", 4.9f);
                Spot(view, "stove", 7.0f);
            });
            Place("agafya_room", AgafyaRoom, view =>
            {
                SideDoor(view, "door", 0.6f, 1);
                Spot(view, "photographs", 4.4f);
            });
            Place("leib_shop", LeibShop, view =>
            {
                SideDoor(view, "door", 0.6f, 1);
                Spot(view, "counter", 5.8f, -1.9f);
            });
            Place("convent", Convent, view =>
            {
                SideDoor(view, "road", 0.6f, 1);
                Spot(view, "gate", 11.5f);
            });
            Place("fence", Fence, view =>
            {
                SideDoor(view, "corner", 0.9f, 1);
                Spot(view, "wicket", 6.4f);
                Spot(view, "yard_gap", 11);
                Spot(view, "window_view", 16);
                Spot(view, "kitchen_gap", 21);
            });
            Place("popov_house", PopovHouse, view =>
            {
                SideDoor(view, "door", 0.6f, 1);
                Spot(view, "yard", 3.6f);
                Spot(view, "bunk", 10.2f);
                Spot(view, "bunks", 13.4f);
                Spot(view, "window", 17);
            });
            Place("lidin_office", LidinOffice, view => Spot(view, "desk", 5.2f, -2.1f));
            Place("interrogation", Interrogation, view => Spot(view, "chair", 4.9f, -1.9f));
            Place("street_1977", Street1977, view =>
            {
                Spot(view, "tram_stop", 2.4f);
                Spot(view, "fence", 10.5f);
                Spot(view, "excavator", 19);
            });

            // One place on a line, so that changes are easy to read.
            var json = "{\n" + string.Join(",\n", spots.Select(p => "  \"" + p.Key + "\": [" + string.Join(", ", p.Value.Select(s => "\"" + s + "\"")) + "]")) + "\n}\n";
            if (!File.Exists(SpotList) || File.ReadAllText(SpotList) != json)
            {
                File.WriteAllText(SpotList, json);
                AssetDatabase.ImportAsset(SpotList);
            }
            Debug.Log("Places: " + spots.Count + ", spots: " + spots.Values.Sum(s => s.Count) + ".");
        }

        /// <summary>Returns the names of the spots in the scene.</summary>
        private static List<string> Make(string place, Action<PlaceView> build, Action<PlaceView> addSpots)
        {
            var path = PlaceLoader.Folder + place + ".unity";
            var exists = File.Exists(path);
            var scene = exists ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = exists ? scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<PlaceView>(true)).FirstOrDefault(v => v != null) : new GameObject(place).AddComponent<PlaceView>();
            if (view == null) throw new ProjectSetup.SetupException("There is no PlaceView in " + path, "В сцене нет PlaceView: " + path);
            if (!exists) build(view);
            var before = view.GetComponentsInChildren<SpotMarker>(true).Length;
            addSpots(view);
            var spots = view.GetComponentsInChildren<SpotMarker>(true);
            if (!exists || spots.Length != before)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, path)) throw new ProjectSetup.SetupException("Could not save " + path, "Не удалось сохранить " + path);
            }
            CheckWays(place, view, spots);
            return spots.Select(s => s.Id).OrderBy(s => s, StringComparer.Ordinal).ToList();
        }

        /// <summary>Alexei must be able to walk from every spot to every other.</summary>
        private static void CheckWays(string place, PlaceView view, SpotMarker[] spots)
        {
            var map = new WalkMap(view.GetComponentsInChildren<WalkLine>(true).Select(l => l.InWorld()));
            if (map.IsEmpty) { Debug.LogError(place + " has no WalkLine to walk on."); return; }
            foreach (var twice in spots.GroupBy(s => s.Id).Where(g => g.Count() > 1)) Debug.LogError(place + " has two spots with the name '" + twice.Key + "'.");

            var stands = spots.Select(s => (s.Id, At: new System.Numerics.Vector2(s.Stand.x, s.Stand.y))).Select(s => (s.Id, s.At, On: map.Nearest(s.At))).ToList();
            foreach (var s in stands.Where(s => System.Numerics.Vector2.Distance(s.At, map.At(s.On)) > 0.5f))
                Debug.LogWarning(place + ": the spot '" + s.Id + "' is far from every WalkLine. Alexei will stand at the closest point.");
            foreach (var s in stands.Skip(1).Where(s => map.Route(stands[0].On, s.On) == null))
                Debug.LogError(place + ": there is no way from '" + stands[0].Id + "' to '" + s.Id + "'.");
        }

        /// <summary>
        /// The house cut open, seen from the side: stairs, landing, corridor, dining room, two bedrooms.
        /// One unit is a metre. The floor is at zero, the ceiling at 3.4.
        /// </summary>
        private static void UpperFloor(PlaceView view)
        {
            const float floor = 0, ceiling = 3.4f;
            view.CameraLimits = new Rect(-9.5f, -4.6f, 53.5f, 9.5f);
            view.Entrance = new Vector2(1, 0);
            var root = view.transform;

            // The house itself
            var house = Group(root, "House");
            GreyArt.Box(house, "Landing wall", -1, floor, 7, ceiling, 0.40f, 0);
            GreyArt.Box(house, "Corridor wall", 7, floor, 17, ceiling, 0.36f, 0);
            GreyArt.Box(house, "Dining room wall", 17, floor, 27, ceiling, 0.42f, 0);
            GreyArt.Box(house, "Daughters' room wall", 27, floor, 35, ceiling, 0.46f, 0);
            GreyArt.Box(house, "Parents' room wall", 35, floor, 43, ceiling, 0.40f, 0);
            GreyArt.Box(house, "Floor", 0, -0.35f, 43.3f, 0, 0.20f, 10);
            GreyArt.Box(house, "Ceiling", -9.5f, ceiling, 43.3f, 3.75f, 0.20f, 10);
            GreyArt.Box(house, "End wall", 43, floor, 43.3f, ceiling, 0.20f, 10);
            foreach (var x in new[] { 7f, 17f, 27f, 35f })
            {
                GreyArt.Box(house, "Doorway", x - 0.15f, 2.2f, x + 0.15f, ceiling, 0.24f, 60);
                GreyArt.Box(house, "Door frame", x - 0.15f, floor, x + 0.15f, 2.2f, 0.31f, 1);
            }

            // Stairs down to the guardroom
            var stairs = Group(root, "Stairs");
            GreyArt.Box(stairs, "Stairwell", -9.5f, -4.6f, 0, ceiling, 0.28f, -1);
            GreyArt.Box(stairs, "Lower floor", -9.5f, -4.6f, -5.2f, -3.6f, 0.20f, 10);
            for (var i = 0; i < 12; i++)
            {
                var left = -5.2f + i * (5.2f / 12);
                GreyArt.Box(stairs, "Step", left, -4.6f, left + 5.2f / 12, -3.6f + (i + 0.5f) * 0.3f, 0.23f, 10);
            }

            // What stands in the rooms
            var things = Group(root, "Things");
            GreyArt.Box(things, "Commandant's door", 3.4f, floor, 4.5f, 2.1f, 0.27f, 2);
            GreyArt.Box(things, "Linen chest", 8.6f, floor, 9.9f, 0.75f, 0.52f, 3);
            GreyArt.Box(things, "Doctor Botkin's door", 11.6f, floor, 12.6f, 2.1f, 0.27f, 2);
            Window(things, "Window with the lamps", 14.6f);
            GreyArt.Box(things, "Lamp", 15.2f, 1.0f, 15.4f, 1.35f, 0.75f, 4);
            GreyArt.Box(things, "Table top", 20.2f, 0.72f, 23.8f, 0.82f, 0.60f, 4);
            GreyArt.Box(things, "Table leg", 20.5f, floor, 20.62f, 0.72f, 0.52f, 3);
            GreyArt.Box(things, "Table leg", 23.38f, floor, 23.5f, 0.72f, 0.52f, 3);
            GreyArt.Box(things, "Chair", 19.3f, floor, 19.8f, 0.45f, 0.50f, 3);
            GreyArt.Box(things, "Chair", 24.2f, floor, 24.7f, 0.45f, 0.50f, 3);
            GreyArt.Box(things, "Dining room lamp", 21.7f, 2.3f, 22.3f, 2.55f, 0.70f, 3);
            Bed(things, "Bed", 28.0f);
            Bed(things, "Bed", 30.3f);
            Window(things, "Painted window", 33.0f);
            Bed(things, "Bed", 36.0f);
            GreyArt.Box(things, "Armchair", 38.7f, floor, 39.6f, 0.95f, 0.52f, 3);
            Window(things, "Corner window", 40.7f);

            // The ways
            Line(root, "Walk floor", new Vector2(0, 0), new Vector2(42.6f, 0));
            Line(root, "Walk stairs", new Vector2(-9, -3.6f), new Vector2(-5.2f, -3.6f), new Vector2(0, 0));
        }

        // ---- The other places, each on one level ----

        private static void Guardroom(PlaceView view)
        {
            var (house, things) = Room(view, 19, 3, 0.36f);
            for (var i = 0; i < 5; i++) GreyArt.Box(things, "Step up", 0.2f, i * 0.42f, 1.7f - i * 0.3f, (i + 1) * 0.42f, 0.24f, 2);
            Table(things, "Duty table", 4.0f, 5.6f);
            GreyArt.Box(things, "Lamp", 4.9f, 0.82f, 5.05f, 1.15f, 0.75f, 5);
            Table(things, "Near table", 7.2f, 8.6f);
            Stove(things, 9.9f);
            Table(things, "Far table", 12.6f, 14.0f);
            Bunks(things, 15.4f);
            GreyArt.Box(things, "Back door", 17.9f, 0, 18.9f, 2.1f, 0.24f, 2);
            GreyArt.Box(house, "Rifles", 2.6f, 0.2f, 3.4f, 1.6f, 0.26f, 2);
        }

        private static void Yard(PlaceView view)
        {
            var (back, things) = Outside(view, 28.5f, 0.52f);
            Fencing(back, 2, 28.5f, 3.2f);
            GreyArt.Box(back, "House wall", -1, 0, 2, 5.2f, 0.34f, -1);
            GreyArt.Box(things, "Back door", 0.4f, 0, 1.4f, 2.1f, 0.22f, 2);
            GreyArt.Box(things, "Bench", 7.0f, 0, 9.0f, 0.45f, 0.42f, 3);
            GreyArt.Box(things, "Washtub", 12.9f, 0, 14.0f, 0.6f, 0.44f, 3);
            GreyArt.Box(things, "Washing", 13.4f, 1.3f, 16.4f, 2.2f, 0.78f, 1);
            for (var row = 0; row < 4; row++)
                for (var i = 0; i < 7 - row; i++) GreyArt.Box(things, "Log", 19.0f + i * 0.42f + row * 0.21f, row * 0.36f, 19.36f + i * 0.42f + row * 0.21f, row * 0.36f + 0.32f, 0.46f, 3);
            GreyArt.Box(things, "Gate", 24.9f, 0, 27.4f, 2.9f, 0.24f, 2);
        }

        private static void Street(PlaceView view)
        {
            var (back, things) = Outside(view, 59, 0.60f);
            Fencing(back, 0, 10, 3.4f);
            GreyArt.Box(things, "House gate", 2.0f, 0, 4.0f, 3.0f, 0.24f, 2);
            GreyArt.Box(things, "Passage by the fence", 7.3f, 0, 8.7f, 3.4f, 0.20f, 2);
            House(back, "Popov house", 10.5f, 16.5f, 4.8f, 0.42f, 13);
            House(back, "Hotel", 17, 22.5f, 5.0f, 0.36f, 19.8f);
            GreyArt.Box(things, "List on the door", 19.55f, 1.25f, 20.05f, 1.85f, 0.88f, 4);
            House(back, "Leib's house", 27, 33, 4.2f, 0.44f, 30);
            GreyArt.Box(things, "Shop sign", 29.1f, 2.4f, 30.9f, 2.9f, 0.70f, 3);
            GreyArt.Box(things, "Market stall", 36.3f, 0, 38.3f, 0.95f, 0.50f, 3);
            GreyArt.Box(things, "Stall roof", 35.9f, 2.3f, 38.7f, 2.6f, 0.56f, 3);
            GreyArt.Box(things, "Pump", 41.9f, 0, 42.2f, 1.3f, 0.26f, 3);
            House(back, "The Gorins' yard", 44, 52, 3.8f, 0.40f, 46);
            GreyArt.Box(things, "Agafya's door", 49.0f, 0, 50.0f, 2.1f, 0.22f, 2);
            GreyArt.Box(back, "Convent far away", 55.5f, 0, 58, 4.4f, 0.54f, -3);
            GreyArt.Box(back, "Convent bell tower", 56.3f, 4.4f, 57.2f, 5.6f, 0.54f, -3);
        }

        private static void Home(PlaceView view)
        {
            var (_, things) = Room(view, 8.6f, 2.5f, 0.34f);
            GreyArt.Box(things, "Door", 0.15f, 0, 1.05f, 2.0f, 0.22f, 2);
            SmallWindow(things, 2.9f);
            GreyArt.Box(things, "Portrait", 4.3f, 1.35f, 4.75f, 1.95f, 0.60f, 2);
            Bed(things, "Bed", 4.6f);
            Stove(things, 7.2f);
        }

        private static void AgafyaRoom(PlaceView view)
        {
            var (_, things) = Room(view, 6.4f, 2.5f, 0.32f);
            GreyArt.Box(things, "Door", 0.15f, 0, 1.05f, 2.0f, 0.22f, 2);
            SmallWindow(things, 2.0f);
            for (var i = 0; i < 3; i++) GreyArt.Box(things, "Son's photograph", 4.5f + i * 0.5f, 1.4f, 4.85f + i * 0.5f, 1.85f, 0.72f, 2);
            Table(things, "Table", 4.7f, 5.9f);
        }

        private static void LeibShop(PlaceView view)
        {
            var (_, things) = Room(view, 8.4f, 2.7f, 0.38f);
            GreyArt.Box(things, "Door", 0.15f, 0, 1.05f, 2.0f, 0.22f, 2);
            SmallWindow(things, 1.7f);
            GreyArt.Box(things, "Counter", 4.6f, 0, 6.8f, 0.95f, 0.50f, 45);
            GreyArt.Box(things, "Coats", 6.4f, 1.0f, 8.0f, 2.1f, 0.24f, 2);
            GreyArt.Box(things, "Sewing machine", 5.0f, 0.95f, 5.5f, 1.3f, 0.20f, 46);
        }

        private static void Convent(PlaceView view)
        {
            var (back, things) = Outside(view, 18, 0.62f);
            GreyArt.Box(back, "Wall", 6, 0, 18, 3.0f, 0.78f, -1);
            GreyArt.Box(back, "Church", 13.5f, 3.0f, 16.5f, 4.6f, 0.70f, -2);
            GreyArt.Box(back, "Dome", 14.4f, 4.6f, 15.6f, 5.6f, 0.48f, -2);
            GreyArt.Box(things, "Gate", 11.6f, 0, 13.6f, 2.6f, 0.30f, 2);
        }

        private static void Fence(PlaceView view)
        {
            var (back, things) = Outside(view, 25, 0.50f);
            GreyArt.Box(back, "The house behind", 3, 3.0f, 24, 5.6f, 0.36f, -2);
            foreach (var x in new[] { 5f, 9f, 13f, 16.1f, 20f }) GreyArt.Box(back, "Whitewashed window", x, 3.9f, x + 1.1f, 5.2f, 0.80f, -1);
            Fencing(back, 0, 25, 3.6f);
            GreyArt.Box(things, "Wicket", 6.3f, 0, 7.5f, 2.3f, 0.22f, 2);
            GreyArt.Box(things, "Gap to the yard", 11.0f, 0.9f, 11.12f, 1.9f, 0.72f, 3);
            GreyArt.Box(things, "Gap to the kitchen", 21.0f, 0.9f, 21.12f, 1.9f, 0.72f, 3);
        }

        private static void PopovHouse(PlaceView view)
        {
            view.CameraLimits = new Rect(-1, -1.6f, 21, 6.4f);
            view.Entrance = new Vector2(1.6f, 0);
            var back = Group(view.transform, "House");
            var things = Group(view.transform, "Things");
            GreyArt.Box(back, "Sky over the yard", -1, 0, 7, 4.8f, 0.52f, -5);
            Fencing(back, -1, 7, 2.8f);
            GreyArt.Box(back, "Room wall", 7, 0, 19.7f, 3.0f, 0.38f, 0);
            GreyArt.Box(back, "Roof", 6.7f, 3.0f, 20, 3.35f, 0.20f, 10);
            GreyArt.Box(back, "Doorway", 6.85f, 2.2f, 7.15f, 3.0f, 0.24f, 60);
            GreyArt.Box(back, "End wall", 19.7f, 0, 20, 3.0f, 0.20f, 10);
            GreyArt.Box(back, "Ground", -1, -0.35f, 20, 0, 0.20f, 10);
            GreyArt.Box(things, "Gate to the street", 0.1f, 0, 1.1f, 2.2f, 0.22f, 2);
            Bunks(things, 9.6f);
            Bunks(things, 13.4f);
            SmallWindow(things, 17.0f);
            Line(view.transform, "Walk floor", new Vector2(0, 0), new Vector2(19.3f, 0));
        }

        private static void LidinOffice(PlaceView view)
        {
            var (_, things) = Room(view, 8.2f, 3.2f, 0.42f);
            GreyArt.Box(things, "Door", 0.15f, 0, 1.15f, 2.2f, 0.24f, 2);
            Table(things, "Desk", 4.2f, 6.3f);
            GreyArt.Box(things, "Papers", 4.6f, 0.82f, 5.3f, 0.95f, 0.88f, 5);
            GreyArt.Box(things, "Cupboard", 6.8f, 0, 7.9f, 2.3f, 0.26f, 2);
            SmallWindow(things, 2.2f);
        }

        private static void Interrogation(PlaceView view)
        {
            var (_, things) = Room(view, 7.6f, 3.0f, 0.28f);
            GreyArt.Box(things, "Door", 0.15f, 0, 1.15f, 2.2f, 0.18f, 2);
            Table(things, "Table", 3.6f, 5.6f);
            GreyArt.Box(things, "Lamp", 4.3f, 0.82f, 4.5f, 1.3f, 0.92f, 5);
            GreyArt.Box(things, "Stool", 2.6f, 0, 3.0f, 0.45f, 0.40f, 3);
            GreyArt.Box(things, "Window with bars", 6.3f, 1.7f, 7.0f, 2.4f, 0.58f, 2);
        }

        private static void Street1977(PlaceView view)
        {
            var (back, things) = Outside(view, 25, 0.66f);
            GreyArt.Box(back, "Block of flats", 0, 0, 5.5f, 5.6f, 0.56f, -4);
            GreyArt.Box(things, "Tram stop", 0.6f, 0, 0.75f, 2.7f, 0.30f, 3);
            GreyArt.Box(things, "Tram stop sign", 0.3f, 2.3f, 1.05f, 2.7f, 0.80f, 4);
            GreyArt.Box(back, "What is left of the house", 12, 0, 23, 2.6f, 0.36f, -3);
            GreyArt.Box(back, "A wall still standing", 12, 2.6f, 14.5f, 4.6f, 0.36f, -3);
            Fencing(back, 7.5f, 16.5f, 1.9f);
            GreyArt.Box(things, "Tracks", 19.4f, 0, 23.0f, 0.7f, 0.22f, 3);
            GreyArt.Box(things, "Cabin", 20.0f, 0.7f, 21.8f, 2.4f, 0.70f, 3);
            GreyArt.Box(things, "Boom", 17.4f, 3.0f, 21.0f, 3.3f, 0.70f, 3);
            GreyArt.Box(things, "Bucket", 17.2f, 2.0f, 17.9f, 3.0f, 0.30f, 3);
        }

        // ---- Pieces ----

        /// <summary>A room from 0 to its width, with a floor, a ceiling, two walls and a line to walk on.</summary>
        private static (Transform House, Transform Things) Room(PlaceView view, float width, float height, float wall)
        {
            view.CameraLimits = new Rect(-0.8f, -1.8f, width + 1.6f, height + 2.9f);
            view.Entrance = new Vector2(1.5f, 0);
            var house = Group(view.transform, "House");
            GreyArt.Box(house, "Wall", 0, 0, width, height, wall, 0);
            GreyArt.Box(house, "Floor", -0.3f, -0.35f, width + 0.3f, 0, 0.20f, 10);
            GreyArt.Box(house, "Ceiling", -0.3f, height, width + 0.3f, height + 0.35f, 0.20f, 10);
            GreyArt.Box(house, "Left wall", -0.3f, 0, 0, height, 0.20f, 10);
            GreyArt.Box(house, "Right wall", width, 0, width + 0.3f, height, 0.20f, 10);
            Line(view.transform, "Walk floor", new Vector2(0.4f, 0), new Vector2(width - 0.4f, 0));
            return (house, Group(view.transform, "Things"));
        }

        /// <summary>Ground and sky from 0 to the width, and a line to walk on.</summary>
        private static (Transform Back, Transform Things) Outside(PlaceView view, float width, float sky)
        {
            view.CameraLimits = new Rect(-1, -1.2f, width + 2, 6.8f);
            view.Entrance = new Vector2(1.5f, 0);
            var back = Group(view.transform, "Back");
            GreyArt.Box(back, "Sky", -1, 0, width + 1, 5.6f, sky, -10);
            GreyArt.Box(back, "Ground", -1, -1.2f, width + 1, 0, 0.26f, 10);
            Line(view.transform, "Walk ground", new Vector2(0, 0), new Vector2(width, 0));
            return (back, Group(view.transform, "Things"));
        }

        private static void Fencing(Transform parent, float left, float right, float top)
        {
            GreyArt.Box(parent, "Fence", left, 0, right, top, 0.33f, -1);
            for (var x = left + 0.5f; x < right; x += 0.5f) GreyArt.Box(parent, "Between boards", x - 0.02f, 0, x + 0.02f, top, 0.25f, 0);
        }

        private static void House(Transform parent, string name, float left, float right, float top, float grey, float door)
        {
            GreyArt.Box(parent, name, left, 0, right, top, grey, -2);
            GreyArt.Box(parent, name + " door", door - 0.55f, 0, door + 0.55f, 2.1f, 0.22f, 2);
            for (var x = left + 0.6f; x + 0.9f < right; x += 1.7f)
                if (x + 0.9f < door - 0.7f || x > door + 0.7f) GreyArt.Box(parent, name + " window", x, 1.2f, x + 0.9f, 2.4f, 0.62f, -1);
        }

        private static void Table(Transform parent, string name, float left, float right)
        {
            GreyArt.Box(parent, name, left, 0.72f, right, 0.82f, 0.60f, 4);
            GreyArt.Box(parent, name + " leg", left + 0.15f, 0, left + 0.27f, 0.72f, 0.52f, 3);
            GreyArt.Box(parent, name + " leg", right - 0.27f, 0, right - 0.15f, 0.72f, 0.52f, 3);
        }

        private static void Stove(Transform parent, float left)
        {
            GreyArt.Box(parent, "Stove", left, 0, left + 1.1f, 1.9f, 0.66f, 2);
            GreyArt.Box(parent, "Stove door", left + 0.3f, 0.3f, left + 0.75f, 0.7f, 0.14f, 3);
        }

        private static void Bunks(Transform parent, float left)
        {
            GreyArt.Box(parent, "Lower bunk", left, 0.35f, left + 1.9f, 0.55f, 0.56f, 3);
            GreyArt.Box(parent, "Upper bunk", left, 1.45f, left + 1.9f, 1.62f, 0.56f, 3);
            GreyArt.Box(parent, "Bunk post", left, 0, left + 0.1f, 1.9f, 0.28f, 4);
            GreyArt.Box(parent, "Bunk post", left + 1.8f, 0, left + 1.9f, 1.9f, 0.28f, 4);
        }

        private static void SmallWindow(Transform parent, float left)
        {
            GreyArt.Box(parent, "Window frame", left - 0.06f, 0.94f, left + 0.96f, 2.06f, 0.24f, 2);
            GreyArt.Box(parent, "Window", left, 1.0f, left + 0.9f, 2.0f, 0.70f, 3);
        }

        private static void Window(Transform parent, string name, float left)
        {
            GreyArt.Box(parent, name + " frame", left - 0.08f, 0.92f, left + 1.48f, 2.58f, 0.30f, 2);
            GreyArt.Box(parent, name, left, 1.0f, left + 1.4f, 2.5f, 0.66f, 3);
        }

        private static void Bed(Transform parent, string name, float left)
        {
            GreyArt.Box(parent, name, left, 0.18f, left + 1.9f, 0.55f, 0.58f, 3);
            GreyArt.Box(parent, name + " head", left - 0.08f, 0, left, 1.0f, 0.30f, 3);
        }

        /// <summary>A spot where somebody can stand. Alexei comes up from the side the offset names.</summary>
        private static SpotMarker Spot(PlaceView view, string id, float x, float stand = -1.1f)
        {
            var spot = view.GetComponentsInChildren<SpotMarker>(true).FirstOrDefault(s => s.Id == id);
            if (spot != null) return null;
            var parent = view.transform.Find("Spots");
            if (parent == null) parent = Group(view.transform, "Spots");
            spot = new GameObject("Spot " + id).AddComponent<SpotMarker>();
            spot.transform.SetParent(parent, false);
            spot.transform.localPosition = new Vector3(x, 0, 0);
            spot.Id = id;
            spot.StandOffset = new Vector2(stand, 0);
            return spot;
        }

        /// <summary>A way out. Alexei stands beside it and looks at it.</summary>
        private static void Door(PlaceView view, string id, Vector2 at, Vector2 stand)
        {
            var spot = Spot(view, id, at.x);
            if (spot == null) return;
            spot.transform.localPosition = at;
            spot.StandOffset = stand;
            spot.IsDoor = true;
            spot.MarkOffset = new Vector2(0, 2.25f);
            spot.Area = new Rect(-1.0f, -0.6f, 2.0f, 3.5f);
        }

        /// <summary>A door in the left or right wall. Side is the way into the place: 1 for right, -1 for left.</summary>
        private static void SideDoor(PlaceView view, string id, float x, int side) => Door(view, id, new Vector2(x, 0), new Vector2(side * 1.0f, 0));

        /// <summary>A door in the back wall. Alexei stands in front of it.</summary>
        private static void FrontDoor(PlaceView view, string id, float x) => Door(view, id, new Vector2(x, 0), Vector2.zero);

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void Line(Transform parent, string name, params Vector2[] points)
        {
            var line = new GameObject(name).AddComponent<WalkLine>();
            line.transform.SetParent(parent, false);
            line.Points = points;
        }
    }
}
