using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class ShadowFacility
{
    // All additions sit above the head, on existing furniture, or flush with the walls.
    // Camera-only meshes stay outside the navigation and AI line-of-sight masks.
    private static void DressFacility()
    {
        for (int row = -1; row <= 1; row += 2)
        {
            for (int column = -1; column <= 1; column += 2)
                DressRoom(column * 12, row * 11, column > 0, row > 0);

            for (int i = 0; i < 4; i++)
            {
                float z = row * (4 + i * 4);
                Detail("Corridor ceiling", 0, 3.75f, z, 7.7f, .24f, 4, metal, true, false);
                if (!PlaceModel("pipe-straight", new Vector3(-2.75f, 3.14f, z), new Vector3(.32f, .36f, 3.8f), facility, stretch: true))
                    Detail("Overhead rail", -2.75f, 3.53f, z, .28f, .30f, 4, trim);
                Detail("Overhead rail", 2.75f, 3.53f, z, .28f, .30f, 4, trim);
                Detail("Transit luminaire", 0, 3.60f, z, 2.4f, .05f, .24f, row > 0 ? teal : amber);
                Detail("Drainage run", -2.8f, .022f, z, .32f, .026f, 3.7f, metal);
                Detail("Safety lane", 2.8f, .024f, z, .09f, .02f, 3.6f, amber);
            }
        }
        PlaceModel("pipe-cornerround", new Vector3(-2.75f, 2.94f, 2.2f), new Vector3(.9f, .54f, .9f), facility);
        PlaceModel("pipe-cornerround", new Vector3(-2.75f, 2.94f, -2.2f), new Vector3(.9f, .54f, .9f), facility);
        CorridorLight(-10, new Color(.47f, .94f, 1f));
        CorridorLight(10, new Color(1f, .71f, .40f));
        Detail("Cross corridor ceiling", 0, 3.75f, 0, 41, .24f, 6.1f, metal, true, false);
        for (int x = -18; x <= 18; x += 4)
        {
            Detail("Conduit tray", x, 3.54f, 0, 3.9f, .22f, .72f, trim);
            Detail("Cross corridor luminaire", x, 3.41f, 0, 2.6f, .04f, .21f, teal);
        }
    }

    private static void CorridorLight(float x, Color color)
    {
        var light = new GameObject("Cross corridor light").AddComponent<Light>();
        light.transform.SetParent(facility, false);
        light.transform.localPosition = new Vector3(x, 3.18f, 0);
        light.type = LightType.Point;
        light.color = color;
        light.range = 9f;
        light.intensity = 1.7f;
        light.shadows = LightShadows.None;
    }

    private static void DressRoom(float x, float z, bool east, bool north)
    {
        int side = north ? 1 : -1;
        float doorway = z - 8 * side;
        Material signal = east ? amber : teal;
        string roomName = east
            ? (north ? "SECURITY CONTROL" : "EQUIPMENT STORAGE")
            : (north ? "EXPERIMENTAL LAB" : "RECEPTION");

        Detail("Ceiling deck", x, 3.75f, z, 16, .24f, 16, metal, true, false);
        Detail("Pressure door header", x, 2.98f, doorway, 3.64f, 1.24f, .78f, trim, true);
        bool fittedDoor = PlaceModel("doorwayopen", new Vector3(x, 0, doorway), new Vector3(3.98f, 3.53f, .65f), facility, stretch: true);
        for (int post = -1; post <= 1; post += 2)
        {
            if (!fittedDoor) Detail("Pressure frame", x + post * 1.87f, 1.27f, doorway, .36f, 2.54f, .80f, metal);
            Detail("Door light", x + post * 1.72f, 1.63f, doorway - side * .42f, .075f, 1.14f, .025f, signal);
            Detail("Bulkhead extension", x + post * 4.9f, 2.84f, doorway, 6.2f, 1.49f, .35f, metal, true);
            Detail("Upper side wall", x + post * 8, 2.84f, z, .35f, 1.49f, 16, metal, true);
        }
        Detail("Upper end wall", x, 2.84f, side * 18.5f, 16, 1.49f, .4f, metal, true);
        Detail("Door sign housing", x, 2.78f, doorway - side * .43f, 3.3f, .47f, .08f, floor);
        PlaceDoorSign(roomName, x, doorway, side);
        PlaceModel("Prop_Fan_Small", new Vector3(x + 4.8f, 2.16f, side * 18.08f),
            new Vector3(1.22f, 1.20f, .32f), facility, stretch: true);

        for (int bay = -6; bay <= 6; bay += 4)
        {
            Detail("Ceiling rib", x, 3.44f, z + bay, 15.5f, .28f, .24f, trim);
            if (!PlaceModel("Prop_Light_Wide", new Vector3(x, 3.25f, z + bay),
                    new Vector3(3.8f, .18f, .36f), facility, stretch: true))
                Detail("Room light panel", x, 3.28f, z + bay, 3.8f, .035f, .24f, signal);
            Detail("Wall inset left", x - 7.77f, 1.28f, z + bay, .12f, 1.46f, 3.56f, floor);
            Detail("Wall inset right", x + 7.77f, 1.28f, z + bay, .12f, 1.46f, 3.56f, floor);
            Detail("Wall status strip left", x - 7.69f, 1.87f, z + bay, .034f, .047f, 2.7f, signal);
            Detail("Wall status strip right", x + 7.69f, 1.87f, z + bay, .034f, .047f, 2.7f, signal);
        }

        for (int i = 0; i < 6; i++)
        {
            float px = x + (i % 2 == 0 ? -5.4f : 5.4f);
            float pz = z + (i / 2 - 1) * 4;
            string replacement = east && !north
                ? StorageModel(i)
                : (!east && !north && i >= 4 ? "machine-wirelesscable" : "desk");
            if (HasModel(replacement)) continue;
            if (!east && north) DetailLabBench(px, pz);
            else if (east && !north) DetailMachine(px, pz, i);
            else if (east || i < 4) DetailMonitor(px, pz, signal, east);
        }
    }

    private static void PlaceDoorSign(string roomName, float x, float doorway, int side)
    {
        Vector3 front = Vector3.back * side;
        var sign = Label(roomName, x, 2.78f, doorway + front.z * .49f, facility, .083f);
        // TextMesh faces local -Z. Point that face into the corridor.
        sign.rotation = Quaternion.LookRotation(-front, Vector3.up);
    }

    private static void DetailLabBench(float x, float z)
    {
        for (int i = -1; i <= 1; i++)
        {
            float px = x + i * .68f;
            Detail("Specimen chamber gasket", px, 1.80f, z, .52f, .075f, .61f, trim);
            Detail("Sample status LED", px, 1.69f, z - .299f, .12f, .037f, .023f, teal);
        }
        Detail("Instrument interface", x, 1.18f, z - .52f, 1.85f, .10f, .20f, floor);
        Detail("Readout", x, 1.234f, z - .52f, 1.45f, .013f, .07f, teal);
    }

    private static void DetailMonitor(float x, float z, Material signal, bool security)
    {
        Detail("Screen bezel", x - .3f, 1.63f, z - .126f, 1.08f, .50f, .016f, floor);
        for (int row = 0; row < 3; row++)
        {
            Detail("Monitor telemetry", x - .43f, 1.75f - row * .11f, z - .136f,
                .59f - row * .09f, .024f, .015f, signal);
            Detail("Monitor status", x + .085f, 1.75f - row * .11f, z - .136f, .079f, .048f, .015f, teal);
        }
        if (!security) return;
        Detail("Security feed housing", x + .70f, 1.84f, z, .67f, .41f, .18f, metal);
        Detail("Security feed", x + .70f, 1.84f, z - .10f, .51f, .30f, .026f, signal);
    }

    private static void DetailMachine(float x, float z, int index)
    {
        if (index % 2 == 0)
        {
            Detail("Rack header", x, 2.17f, z, 2.62f, .26f, 1.37f, metal);
            Detail("Rack status bar", x, 2.16f, z - .70f, 1.87f, .05f, .025f, amber);
            return;
        }
        Detail("Hydraulic casing", x, .86f, z - .75f, 1.45f, .35f, .08f, trim);
        for (int i = -3; i <= 3; i++)
            Detail("Machine cooling fin", x + i * .18f, .84f, z - .81f, .055f, .24f, .06f, floor);
        Detail("Identification plate", x, 1.065f, z + .28f, .72f, .04f, .32f, amber);
    }

    private static Transform Detail(string name, float x, float y, float z, float w, float h, float d,
        Material material, bool cameraSolid = false, bool castShadow = true)
    {
        var part = Box(name, x, y, z, w, h, d, material, facility, cameraSolid);
        if (cameraSolid) part.gameObject.layer = 2;
        if (!cameraSolid || !castShadow) part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return part;
    }
}
