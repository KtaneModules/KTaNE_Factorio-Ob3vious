using KModkit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class FactorioModule : MonoBehaviour
{
    public enum WidgetType
    {
        SerialNumber = 0,
        Battery = 1,
        Indicator = 2,
        Port = 3,
        Multiple = 4,
        Modded = 5,
    };

    //just as it looks in the manual
    private static int[] _beltGrid =
    {
        1, 1, 1, 1, 2,
        0, 1, 1, 2, 2,
        0, 0, -1, 2, 2,
        0, 0, 3, 3, 2,
        0, 3, 3, 3, 3,
    };

    private static string[] _serialLookup =
    {
        "05EJOTZ",
        "16AFKPU",
        "27BGLQV",
        "38CHMRW",
        "49DINSX",
    };

    private static int[] _materialTable =
    {
        32, 23, 19, 28, -1,
        21, 16, 11, 7, 24,
        22, 6, 0, 10, 15,
        27, 20, 13, 18, 26,
        31, 25, 17, 29, 30,
    };

    private static int _goalProgress = 5000;

    public static List<AssemblyMaterial> Materials { get; private set; }
    public static List<AssemblyRecipe> Recipes { get; private set; }

    public GameObject FactoryBoard;
    public GameObject[] StationModels;
    public GameObject[] ItemModels;

    private FactoryField _factory;

    private AssemblyMaterial[] _solution;
    private int _progress;

    public List<KMSelectable> FieldButtons;
    public List<KMSelectable> HotbarButtons;
    public List<Material> MeshMaterials;

    private int _hotbarState = -1;
    private int _placementOrientation = 0;
    private bool _deleting = false;

    private int _moduleId;
    private static int _moduleIdCounter = 1;
    private bool _solved = false;

    void Awake()
    {
        InitialiseMaterials();
    }

    void Start()
    {
        _moduleId = _moduleIdCounter++;

        if (Application.isEditor)
            GetComponent<KMBombModule>().OnActivate += Activate;
        else
            Activate();
    }

    void Update()
    {

    }

    private void Activate()
    {
        int width = 15;
        int height = 12;

        List<List<WidgetType>> widgetsEnumerated = new List<List<WidgetType>>();
        int serialDirection = OrganiseWidgets(widgetsEnumerated);
        List<int>[] materials = PickMaterials(widgetsEnumerated, width - 4, height - 4);

        int[] beltGridNew = CalculateBelts(widgetsEnumerated, materials, serialDirection);
        _solution = CalculateSolution(beltGridNew, serialDirection);

        _factory = new FactoryField(width, height);

        AddFieldButtons(width, height);
        AddHotbarButtons(9);

        SetUpGenerators(materials);

        UpdateSelectables();

        _factory.OnCleanup += (added, removed) =>
        {
            if (added)
                GetComponent<KMAudio>().PlaySoundAtTransform("stationPlace", transform);

            if (removed)
                GetComponent<KMAudio>().PlaySoundAtTransform("stationDelete", transform);

            if (added || removed)
                UpdateSelectables();
        };

        foreach (MeshRenderer renderer in StationModels[7].GetComponentsInChildren<MeshRenderer>())
            renderer.enabled = false;

        foreach (MeshRenderer renderer in ItemModels.First().transform.parent.GetComponentsInChildren<MeshRenderer>())
            renderer.enabled = false;

        StartCoroutine(_factory.RunFactory());
    }

    private void AddFieldButtons(int width, int height)
    {
        while (true)
        {
            KMSelectable nextButton = Instantiate(FieldButtons[0], FieldButtons[0].transform.parent);
            nextButton.transform.localScale = FieldButtons[0].transform.localScale;
            nextButton.transform.localPosition = FieldButtons[0].transform.localPosition + new Vector3(FieldButtons.Count % width, 0, FieldButtons.Count / width);
            FieldButtons.Add(nextButton);

            if (FieldButtons.Count >= width * height)
                break;
        }

        for (int i = 0; i < FieldButtons.Count; i++)
        {
            int i2 = i;
            FieldButtons[i].OnInteract += () =>
            {
                FieldButtonPress(i2 % width, i2 / width);
                return false;
            };
        }
    }

    private void AddHotbarButtons(int amount)
    {
        while (true)
        {
            KMSelectable nextButton = Instantiate(HotbarButtons[0], HotbarButtons[0].transform.parent);
            nextButton.transform.localScale = HotbarButtons[0].transform.localScale;
            nextButton.transform.localPosition = HotbarButtons[0].transform.localPosition + new Vector3(HotbarButtons.Count, 0, 0);
            HotbarButtons.Add(nextButton);

            if (HotbarButtons.Count >= amount)
                break;
        }

        for (int i = 0; i < HotbarButtons.Count; i++)
        {
            int stationIndex = i + (i < 7 ? 0 : 1);
            StationModels[stationIndex].transform.SetParent(HotbarButtons[i].transform.GetChild(1));
            StationModels[stationIndex].transform.localScale = Vector3.one;
            StationModels[stationIndex].transform.localPosition = Vector3.zero;
            StationModels[stationIndex].transform.localEulerAngles = new Vector3(0, _placementOrientation * 90, 0);
            int i2 = i;
            HotbarButtons[i].OnInteract += () =>
            {
                HotbarButtonPress(i2);
                return false;
            };
        }

        StationModels[10].transform.SetParent(HotbarButtons.First().transform.parent);
        StationModels[10].transform.localScale = Vector3.one;
        StationModels[10].transform.localPosition = HotbarButtons[6].transform.localPosition;
        StationModels[10].transform.localEulerAngles = new Vector3(0, _placementOrientation * 90, 0);
        StationModels[10].GetComponentInChildren<TextMesh>().text = "0.0%";
    }

    private void HotbarButtonPress(int index)
    {
        GetComponent<KMAudio>().PlaySoundAtTransform("hotbarClick", transform);
        switch (index)
        {
            case 0:
            case 1:
            case 2:
            case 3:
            case 4:
            case 5:
            case 6:
                if (FetchAccessibleFieldButtons(index).Any())
                    _hotbarState = index;
                else
                    _hotbarState = -1;
                break;
            case 7:
                _placementOrientation = (_placementOrientation + 1) % 4;

                foreach (KMSelectable button in HotbarButtons)
                    if (button.transform.GetChild(1).childCount > 0)
                        button.transform.GetChild(1).GetChild(0).localEulerAngles = new Vector3(0, _placementOrientation * 90, 0);

                if (_hotbarState == 7)
                    _hotbarState = -1;
                break;
            case 8:
                if (_deleting)
                    _factory.ClearNonGenerators();
                else
                    StartCoroutine(AllowWipe(0.5f));

                if (FetchAccessibleFieldButtons(7).Any())
                    _hotbarState = 7;
                else
                    _hotbarState = -1;
                break;
        }
        UpdateSelectables();
    }

    private void FieldButtonPress(int x, int y)
    {
        if (FieldButtons[x + y * _factory.Width].enabled == false)
            return;

        GetComponent<KMAudio>().PlaySoundAtTransform("tileClick", transform);

        int currentPlacementOrientation = _placementOrientation;
        int currentHotbarState = _hotbarState;
        switch (currentHotbarState)
        {
            case 0:
            case 1:
            case 2:
            case 3:
                //belts
                {
                    FactoryBeltStation station = new FactoryBeltStation(_factory, new int[] { x, y }, currentPlacementOrientation, (currentHotbarState & 2) != 0, (currentHotbarState == 1) || (currentHotbarState == 2));
                    _factory.Add(station);
                    station.OnAdd += () =>
                    {
                        GameObject belt = Instantiate(StationModels[currentHotbarState], FactoryBoard.transform);
                        belt.transform.localPosition = new Vector3(x, 0, y);
                        belt.transform.localEulerAngles = new Vector3(0, currentPlacementOrientation * 90, 0);

                        FactoryBeltModel model = new FactoryBeltModel(station, belt);
                        station.Model = model;
                        station.OnRemove += () =>
                        {
                            model.Destroy();
                        };

                        UpdateSelectables();
                    };
                }
                break;
            case 4:
                //inserters
                {
                    FactoryInserterStation station = new FactoryInserterStation(_factory, new int[] { x, y }, currentPlacementOrientation);
                    _factory.Add(station);
                    station.OnAdd += () =>
                    {
                        GameObject inserter = Instantiate(StationModels[4], FactoryBoard.transform);
                        inserter.transform.localPosition = new Vector3(x, 0, y);
                        inserter.transform.localEulerAngles = new Vector3(0, currentPlacementOrientation * 90, 0);

                        FactoryInserterModel model = new FactoryInserterModel(station, inserter);
                        station.Model = model;
                        station.OnRemove += () =>
                        {
                            model.Destroy();
                        };

                        UpdateSelectables();
                    };
                }
                break;
            case 5:
                //assemblers
                {
                    if (currentPlacementOrientation > 1)
                    {
                        if (currentPlacementOrientation == 3)
                            x--;
                        if (currentPlacementOrientation == 2)
                            y--;
                        currentPlacementOrientation -= 2;
                    }
                    FactoryAssemblyStation station = new FactoryAssemblyStation(_factory, new int[] { x, y }, currentPlacementOrientation == 1);
                    _factory.Add(station);
                    station.OnAdd += () =>
                    {
                        GameObject assembler = Instantiate(StationModels[5], FactoryBoard.transform);
                        assembler.transform.localPosition = new Vector3(x + 0.5f * currentPlacementOrientation, 0, y + 0.5f * (1 - currentPlacementOrientation));
                        assembler.transform.localEulerAngles = new Vector3(0, currentPlacementOrientation * 90, 0);

                        FactoryAssemblyModel model = new FactoryAssemblyModel(station, assembler, this);
                        station.Model = model;
                        station.OnRemove += () =>
                        {
                            model.Destroy();
                        };

                        UpdateSelectables();
                    };
                }
                break;
            case 6:
                //receptacle
                {
                    Transform receptacleParent = StationModels[6].transform.parent;

                    FactoryReceptacleStation station = new FactoryReceptacleStation(_factory, new int[] { x, y }, EvaluateOutputQuality);
                    _factory.Add(station);
                    station.OnAdd += () =>
                    {
                        GameObject receptacle = StationModels[6];
                        receptacle.transform.SetParent(FactoryBoard.transform);
                        receptacle.transform.localScale = Vector3.one;
                        receptacle.transform.localPosition = new Vector3(x, 0, y);
                        receptacle.transform.localEulerAngles = new Vector3(0, currentPlacementOrientation * 90, 0);

                        FactoryReceptacleModel model = new FactoryReceptacleModel(station, receptacle);

                        station.OnRemove += () =>
                        {
                            receptacle.transform.SetParent(receptacleParent);
                            receptacle.transform.localScale = Vector3.one;
                            receptacle.transform.localPosition = new Vector3();
                        };

                        UpdateSelectables();
                    };

                    _hotbarState = -1;
                }
                break;
            case 7:
                //destroy
                _factory.Remove(_factory.Get(new int[] { x, y }));
                break;
        }
        if (FetchAccessibleFieldButtons(7).Count == 0)
            _hotbarState = -1;
        UpdateSelectables();
    }

    private List<KMSelectable> FetchAccessibleFieldButtons(int hotbarState)
    {
        if (hotbarState == -1)
            return new List<KMSelectable>();

        List<KMSelectable> valid = new List<KMSelectable>();
        for (int i = 0; i < FieldButtons.Count; i++)
        {
            int x = i % _factory.Width;
            int y = i / _factory.Width;

            //if (x == 0 || y == 0 || x == _factory.Width - 1 || y == _factory.Height - 1)
            //    continue;

            if (_factory.Get(new int[] { x, y }) is FactoryGeneratorStation)
                continue;

            bool? occupied = _factory.GetFutureOccupied(new int[] { x, y });

            if (hotbarState == 7)
            {
                if (occupied == true)
                    valid.Add(FieldButtons[i]);
                continue;
            }

            if (hotbarState == 6 && _factory.HasReceptacle())
                continue;

            FactoryStation station = _factory.Get(new int[] { x, y });
            if (occupied != false && !(hotbarState == 2 && station is FactoryBeltStation && !((FactoryBeltStation)station).StartTop && !((FactoryBeltStation)station).EndTop))
                continue;

            //if (hotbarState == 5 &&
            //    (_factory.GetFutureOccupied(new int[] { x + new int[] { 0, 1, 0, -1 }[_placementOrientation], y + new int[] { 1, 0, -1, 0 }[_placementOrientation] }) != false
            //    || new bool[] { y >= _factory.Height - 2, x >= _factory.Width - 2, y <= 1, x <= 1 }[_placementOrientation]))
            //    continue;
            if (hotbarState == 5 &&
                (_factory.GetFutureOccupied(new int[] { x + new int[] { 0, 1, 0, -1 }[_placementOrientation], y + new int[] { 1, 0, -1, 0 }[_placementOrientation] }) != false
                || new bool[] { y >= _factory.Height - 1, x >= _factory.Width - 1, y <= 0, x <= 0 }[_placementOrientation]))
                continue;

            valid.Add(FieldButtons[i]);
        }

        return valid;
    }

    private void UpdateSelectables()
    {
        List<KMSelectable> validTiles = FetchAccessibleFieldButtons(_hotbarState);

        KMSelectable module = GetComponent<KMSelectable>();
        foreach (KMSelectable tile in FieldButtons)
            tile.enabled = false;
        foreach (KMSelectable tile in validTiles)
            tile.enabled = true;
        module.Children = FieldButtons.Select(x => validTiles.Contains(x) ? x : null).Concat(HotbarButtons).ToArray();
        module.ChildRowLength = _factory.Width;
        module.UpdateChildren();

        for (int i = 0; i < HotbarButtons.Count; i++)
            HotbarButtons[i].GetComponent<MeshRenderer>().material = MeshMaterials[new int[] { 0, 1, 2, 3, 4, 5, 6, -2, 7 }[i] == _hotbarState ? 3 : 2];
    }

    private int OrganiseWidgets(List<List<WidgetType>> widgetsEnumerated = null)
    {
        Dictionary<Transform, WidgetType> widgets = WidgetReflectionTools.GetPortsMapped(this);

        Log("Found {0} widgets including the serial number.", widgets.Count);

        float margin = 0.05f;

        Vector3[] directions = new Vector3[] { new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(-1, 0, 0) };
        List<KeyValuePair<float, WidgetType>>[] widgetData = new List<KeyValuePair<float, WidgetType>>[4];
        for (int i = 0; i < widgetData.Length; i++)
            widgetData[i] = new List<KeyValuePair<float, WidgetType>>();

        int serialDirection = -2;

        foreach (KeyValuePair<Transform, WidgetType> item in widgets)
        {
            //Debug.Log("found: " + item.Key + " - " + item.Value);

            Vector3 widgetUp = (transform.worldToLocalMatrix * (item.Key.localToWorldMatrix * new Vector3(0, 1, 0))).normalized;
            int direction = directions.IndexOf(x => Vector3.Dot(x, widgetUp) > Mathf.Sqrt(0.75f));

            //Debug.Log("facing: " + new string[] { "up", "right", "down", "left" }[direction]);

            if (item.Value == WidgetType.SerialNumber)
            {
                serialDirection = direction;
                Log("The serial number is on the {0}.", new string[] { "top", "right", "bottom", "left" }[direction]);
                continue;
            }

            Vector3 widgetPosition = transform.worldToLocalMatrix * item.Key.position;
            float position = Vector3.Dot(directions[(direction + 1) % 4], widgetPosition);

            //Debug.Log("relative at: " + widgetPosition);
            //Debug.Log("relative at: " + position);

            widgetData[direction].Add(new KeyValuePair<float, WidgetType>(position, item.Value));
        }

        if (serialDirection < 0)
            Log("The serial number could not be found facing a valid direction. Using top instead.");

        if (widgetsEnumerated == null)
            widgetsEnumerated = new List<List<WidgetType>>();
        widgetsEnumerated.Clear();
        foreach (List<KeyValuePair<float, WidgetType>> side in widgetData)
        {
            List<List<KeyValuePair<float, WidgetType>>> clustered = side.Select(x => new List<KeyValuePair<float, WidgetType>> { x }).ToList();

            bool unsuccessful = true;
            while (unsuccessful)
            {
                unsuccessful = false;
                for (int i = 0; i < clustered.Count; i++)
                    for (int j = i + 1; j < clustered.Count; j++)
                        if (clustered[i].Any(x => clustered[j].Any(y => Mathf.Abs(x.Key - y.Key) < margin)))
                        {
                            unsuccessful |= true;
                            //Debug.Log("joined " + clustered[i].Join(",") + " and " + clustered[j].Join(","));
                            clustered[i].AddRange(clustered[j]);
                            clustered.RemoveAt(j);
                        }
            }

            widgetsEnumerated.Add(clustered.OrderBy(x => x.First().Key).Select(x => x.Count > 1 ? WidgetType.Multiple : x.First().Value).ToList());
            Log("The {0} side reads: {1}.", new string[] { "top", "right", "bottom", "left" }[widgetsEnumerated.Count - 1], widgetsEnumerated.Last().Count == 0 ? "Nothing" : widgetsEnumerated.Last().Join(", "));
        }

        return serialDirection;
    }

    private List<int>[] PickMaterials(List<List<WidgetType>> edgeworkData, int width, int height)
    {
        List<int>[] materials = new List<int>[4];
        int hmax = (width + 1) / 2;
        int vmax = (height + 1) / 2;

        List<List<int>> requesters = new List<List<int>>();
        List<List<int>> altRequesters = new List<List<int>>();
        List<List<int>> leftovers = new List<List<int>>();

        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = new List<int>();
            if (edgeworkData[i].Count > (i % 2 == 0 ? hmax : vmax))
            {
                for (int j = 0; j < (i % 2 == 0 ? hmax : vmax); j++)
                    altRequesters.Add(materials[i]);
                continue;
            }
            for (int j = 0; j < edgeworkData[i].Count; j++)
                requesters.Add(materials[i]);
            for (int j = 0; j < (i % 2 == 0 ? hmax : vmax) - edgeworkData[i].Count; j++)
                leftovers.Add(materials[i]);
        }
        requesters.Shuffle();
        Queue<List<int>> requesterQueue = new Queue<List<int>>(requesters);
        Queue<int> values = new Queue<int>();
        while (requesterQueue.Count > 0)
        {
            while (requesterQueue.Count > 0 && values.Count > 0)
                requesterQueue.Dequeue().Add(values.Dequeue());
            if (requesterQueue.Count > 0)
                values = new Queue<int>(Enumerable.Range(0, 4).ToList().Shuffle());
        }
        altRequesters.Shuffle();
        Queue<List<int>> altRequesterQueue = new Queue<List<int>>(altRequesters);
        while (altRequesterQueue.Count > 0)
        {
            while (altRequesterQueue.Count > 0 && values.Count > 0)
                altRequesterQueue.Dequeue().Add(values.Dequeue() + 4);
            if (altRequesterQueue.Count > 0)
                values = new Queue<int>(Enumerable.Range(0, 4).ToList().Shuffle());
        }
        if (requesters.Count + altRequesters.Count < 4)
        {
            leftovers.Shuffle();
            Queue<List<int>> leftoverQueue = new Queue<List<int>>(leftovers);
            while (values.Count > 0)
                leftoverQueue.Dequeue().Add(values.Dequeue() + 4);
        }

        for (int i = 0; i < materials.Length; i++)
        {
            materials[i].Shuffle();
            Log("The {0} side materials are: {1}.", new string[] { "top", "right", "bottom", "left" }[i], materials[i].Count == 0 ? "Nothing" : materials[i].Select(x => new string[] { "Iron", "Copper Wire", "Stone", "Wood" }[x % 4] + (x < 4 ? "(lit)" : "(unlit)")).Join(", "));
        }

        return materials;
    }

    private int[] CalculateBelts(List<List<WidgetType>> widgets, List<int>[] baseMaterials, int serialDirection)
    {
        int[] newFlow = new int[25];
        for (int i = 0; i < newFlow.Length; i++)
            newFlow[i] = -2;

        if (serialDirection < 0)
            serialDirection = 0;

        for (int i = 0; i < baseMaterials.Length; i++)
        {
            List<int> usefulMaterials = baseMaterials[i].Where(x => x < 4).ToList();
            if (usefulMaterials.Count == 0)
                continue;

            for (int j = 0; j < usefulMaterials.Count; j++)
            {
                int xpos = (int)widgets[i][j] - 1;
                int ypos = usefulMaterials[j];
                for (int k = 0; k < i; k++)
                {
                    int swap = xpos;
                    xpos = 4 - ypos;
                    ypos = swap;
                }
                int index = xpos + 5 * ypos;
                Log("Changing {0} to {1}.", "ABCDE"[xpos].ToString() + (ypos + 1), new string[] { "down", "left", "up", "right" }[i]);
                if (newFlow[index] >= -1 && newFlow[index] != (i + 2) % 4)
                {
                    Log("Directional conflict created at {0}.", "ABCDE"[xpos].ToString() + (ypos + 1));
                    newFlow[index] = -1;
                }
                else
                    newFlow[index] = (i + 2) % 4;
            }
        }
        for (int i = 0; i < 25; i++)
        {
            int xpos = i % 5;
            int ypos = i / 5;
            for (int j = 0; j < serialDirection; j++)
            {
                int swap = xpos;
                xpos = 4 - ypos;
                ypos = swap;
            }
            int index = xpos + 5 * ypos;
            if (newFlow[index] == -2)
                newFlow[index] = _beltGrid[index];
            if (newFlow[index] == -1)
                newFlow[index] = (serialDirection + (i >= 20 ? 0 : 2)) % 4;
        }

        Log("The final grid looks as follows: {0}.", Enumerable.Range(0, newFlow.Length / 5).Select(i => newFlow.Select(x => "URDL"[x]).Join("").Substring(i * 5, 5)).Join("/"));

        return newFlow;
    }

    public AssemblyMaterial[] CalculateSolution(int[] belts, int serialDirection)
    {
        string serial = GetComponent<KMBombInfo>().GetSerialNumber();
        Log("The serial number is: {0}.", serial);

        if (serialDirection < 0)
            serialDirection = 0;

        AssemblyMaterial[] solutionMaterials = new AssemblyMaterial[serial.Length / 2];
        for (int i = 0; i < serial.Length / 2; i++)
        {
            int xpos = 4 - _serialLookup.IndexOf(x => x.Contains(serial[i]));
            int ypos = 4 - _serialLookup.IndexOf(x => x.Contains(serial[i + serial.Length / 2]));
            for (int j = 0; j < serialDirection; j++)
            {
                int swap = xpos;
                xpos = 4 - ypos;
                ypos = swap;
            }

            int xposOld = xpos;
            int yposOld = ypos;

            List<int> visited = new List<int>();

            while (!visited.Contains(xpos + 5 * ypos))
            {
                visited.Add(xpos + 5 * ypos);
                switch (belts[xpos + 5 * ypos])
                {
                    case 0:
                        ypos--;
                        break;
                    case 1:
                        xpos++;
                        break;
                    case 2:
                        ypos++;
                        break;
                    case 3:
                        xpos--;
                        break;
                    default:
                        throw new System.Exception();
                }
            }

            xpos = visited.Last() % 5;
            ypos = visited.Last() / 5;

            int matID = _materialTable[xpos + 5 * ypos];
            AssemblyMaterial material = matID == -1 ? null : Materials[matID];

            Log("Starting at {0} leads to {1}. The target item is {2}.", "ABCDE"[xposOld].ToString() + (yposOld + 1), "ABCDE"[xpos].ToString() + (ypos + 1), (material == null ? "Nothing" : material.Name));
            solutionMaterials[i] = material;
        }
        return solutionMaterials;
    }

    public void EvaluateOutputQuality(AssemblyMaterial item)
    {
        if (!(item is AssemblyModuleMaterial))
        {
            Log("You inputted {0}, which is not a module. Strike!", item.Name);
            _factory.RemoveReceptacle();
            if (!_solved)
                GetComponent<KMBombModule>().HandleStrike();
            return;
        }
        List<AssemblyMaterial> inputs = ((AssemblyModuleMaterial)item).Parts.Where(x => x != null).ToList();

        List<AssemblyMaterial> targetCopy = _solution.Where(x => x != null).ToList();
        foreach (AssemblyMaterial input in inputs)
        {
            int foundIndex = targetCopy.IndexOf(input);
            if (foundIndex == -1)
            {
                Log("You inputted a module with: {0}. It contains at least one incorrect item. Strike!", inputs.Count == 0 ? "Nothing" : inputs.Select(x => x.Name).Join(", "));
                _factory.RemoveReceptacle();
                if (!_solved)
                    GetComponent<KMBombModule>().HandleStrike();
                return;
            }
            targetCopy.RemoveAt(foundIndex);
        }

        Log("You inputted a module with: {0}. This is valid and {1} steps away from perfect quality.", inputs.Count == 0 ? "Nothing" : inputs.Select(x => x.Name).Join(", "), targetCopy.Count);
        _progress += new int[] { 1, 10, 100, 1000 }[3 - targetCopy.Count];
        if (_progress > _goalProgress)
            _progress = _goalProgress;

        string progressPercentage = (100f * (float)_progress / (float)_goalProgress).ToString("0.0") + "%";
        if (!_solved)
            Log("The new progress percentage reads: {0}.", progressPercentage);
        StationModels[10].GetComponentInChildren<TextMesh>().text = progressPercentage;

        if (_progress >= _goalProgress && !_solved)
        {
            Log("Sufficient production has been achieved. Solve!", progressPercentage);
            GetComponent<KMBombModule>().HandlePass();
            _solved = true;
        }
    }

    private void SetUpGenerators(List<int>[] generators)
    {
        List<int>[] generatorsNew = new List<int>[generators.Length];
        for (int i = 0; i < generators.Length; i++)
        {
            int totalRequired = i % 2 == 0 ? _factory.Width - 4 : _factory.Height - 4;
            List<bool> value = Enumerable.Repeat(true, generators[i].Count).Concat(Enumerable.Repeat(false, totalRequired - generators[i].Count * 2 + 1)).ToList();
            value.Shuffle();
            generatorsNew[i] = new List<int>();
            Queue<int> generatorQueue = new Queue<int>(generators[i]);
            foreach (bool val in value)
            {
                if (val)
                    generatorsNew[i].Add(generatorQueue.Dequeue());
                generatorsNew[i].Add(-1);
            }
            generatorsNew[i].RemoveAt(totalRequired);
            //Debug.Log(generatorsNew[i].Join(","));
        }

        for (int i = 0; i < generatorsNew.Length; i++)
        {
            for (int j = 0; j < generatorsNew[i].Count; j++)
            {
                int x, y;
                if (generatorsNew[i][j] < 0)
                    continue;
                switch (i)
                {
                    case 0:
                        x = 2 + j;
                        y = _factory.Height - 1;
                        break;
                    case 1:
                        x = _factory.Width - 1;
                        y = _factory.Height - 1 - (2 + j);
                        break;
                    case 2:
                        x = _factory.Width - 1 - (2 + j);
                        y = 0;
                        break;
                    case 3:
                        x = 0;
                        y = 2 + j;
                        break;
                    default:
                        x = -1;
                        y = -1;
                        break;
                }
                BuildGenerator(x, y, (i + 2) % 4, generatorsNew[i][j] % 4, generatorsNew[i][j] < 4);
            }
        }
    }

    private void BuildGenerator(int x, int y, int direction, int type, bool lit)
    {

        GameObject generator = Instantiate(StationModels[7], FactoryBoard.transform);
        generator.transform.localPosition = new Vector3(x, 0, y);
        generator.transform.localEulerAngles = new Vector3(0, direction * 90, 0);

        generator.transform.GetChild(2).GetChild(0).GetComponent<MeshRenderer>().material = MeshMaterials[lit ? 1 : 0];

        FactoryBeltStation station = new FactoryGeneratorStation(_factory, new int[] { x, y }, direction, Materials[type + 1]);
        FactoryBeltModel model = new FactoryBeltModel(station, generator, this);
        station.Model = model;

        _factory.Add(station);
    }

    private IEnumerator AllowWipe(float timer)
    {
        _deleting = true;
        yield return new WaitForSeconds(timer);
        _deleting = false;
    }

    private void InitialiseMaterials()
    {
        if (Materials != null)
            return;

        Materials = new List<AssemblyMaterial>
        {
            new AssemblyMaterial("Junk", 0),

            new AssemblyMaterial("Iron", 1),
            new AssemblyMaterial("Copper Wire", 2),
            new AssemblyMaterial("Stone", 3),
            new AssemblyMaterial("Wood", 4),

            new AssemblyModuleMaterial(5),
            new AssemblyMaterial("LED", 6),
            new AssemblyMaterial("Dial", 7),
            new AssemblyMaterial("Mechanical Parts", 8),
            new AssemblyMaterial("Wire Coil", 9),
            new AssemblyMaterial("Button", 10),
            new AssemblyMaterial("Insulated Wire", 11),
            new AssemblyMaterial("Glass", 12),
            new AssemblyMaterial("Lever", 13),
            new AssemblyMaterial("Frame", 14),

            new AssemblyMaterial("Hinge", 15),
            new AssemblyMaterial("Speaker", 16),
            new AssemblyMaterial("Antenna", 17),
            new AssemblyMaterial("Lightbulb", 18),
            new AssemblyMaterial("Microchip", 19),
            new AssemblyMaterial("Panel", 20),
            new AssemblyMaterial("Clock", 21),
            new AssemblyMaterial("Shape", 22),

            new AssemblyMaterial("LED Matrix", 23),
            new AssemblyMaterial("Simon Key", 24),
            new AssemblyMaterial("Projector", 25),
            new AssemblyMaterial("Servo", 26),
            new AssemblyMaterial("Contraption", 27),
            new AssemblyMaterial("Keypad", 28),
            new AssemblyMaterial("Display", 29),

            new AssemblyMaterial("Touchscreen", 30),
            new AssemblyMaterial("Simon Keypad", 31),
            new AssemblyMaterial("Inexplicable", 32),
        };

        Recipes = new List<AssemblyRecipe>
        {
            new AssemblyRecipe(Materials[1], Materials[1], Materials[5]),
            new AssemblyRecipe(Materials[1], Materials[2], Materials[6]),
            new AssemblyRecipe(Materials[1], Materials[3], Materials[7]),
            new AssemblyRecipe(Materials[1], Materials[4], Materials[8]),
            new AssemblyRecipe(Materials[2], Materials[2], Materials[9]),
            new AssemblyRecipe(Materials[2], Materials[3], Materials[10]),
            new AssemblyRecipe(Materials[2], Materials[4], Materials[11]),
            new AssemblyRecipe(Materials[3], Materials[3], Materials[12]),
            new AssemblyRecipe(Materials[3], Materials[4], Materials[13]),
            new AssemblyRecipe(Materials[4], Materials[4], Materials[14]),

            new AssemblyRecipe(Materials[1], Materials[8], Materials[15]),
            new AssemblyRecipe(Materials[1], Materials[9], Materials[16]),
            new AssemblyRecipe(Materials[1], Materials[14], Materials[17]),
            new AssemblyRecipe(Materials[2], Materials[12], Materials[18]),
            new AssemblyRecipe(Materials[2], Materials[14], Materials[19]),
            new AssemblyRecipe(Materials[3], Materials[14], Materials[20]),
            new AssemblyRecipe(Materials[4], Materials[8], Materials[21]),
            new AssemblyRecipe(Materials[4], Materials[14], Materials[22]),

            new AssemblyRecipe(Materials[6], Materials[6], Materials[23]),
            new AssemblyRecipe(Materials[6], Materials[10], Materials[24]),
            new AssemblyRecipe(Materials[6], Materials[12], Materials[25]),
            new AssemblyRecipe(Materials[8], Materials[9], Materials[26]),
            new AssemblyRecipe(Materials[8], Materials[14], Materials[27]),
            new AssemblyRecipe(Materials[10], Materials[10], Materials[28]),
            new AssemblyRecipe(Materials[12], Materials[14], Materials[29]),

            new AssemblyRecipe(Materials[2], Materials[29], Materials[30]),
            new AssemblyRecipe(Materials[24], Materials[24], Materials[31]),
            new AssemblyRecipe(Materials[0], Materials[0], Materials[32]),
        };
    }

    private void Log(string text, params object[] args)
    {
        Debug.LogFormat("[Factorio #{0}] {1}", _moduleId, string.Format(text, args));
    }

#pragma warning disable 414
    private string TwitchHelpMessage = "'!{0} rotate belt B5 C5' to press rotate, belt, B5, and C5. Hotbar slots are labeled: belt, beltup, belthigh, beltdown, inserter, assembler, receptacle, rotate, delete.";
#pragma warning restore 414
    IEnumerator ProcessTwitchCommand(string command)
    {
        yield return null;
        if (_factory == null)
        {
            yield return "sendtochaterror Please wait for the module to be ready.";
            yield break;
        }

        command = command.ToLowerInvariant();
        string[] commands = command.Split(' ');

        List<string> validCommands = new List<string> { "belt", "beltup", "belthigh", "beltdown", "inserter", "assembler", "receptacle", "rotate", "delete" };
        foreach (string cmd in commands)
        {
            int hotbarIndex = validCommands.IndexOf(cmd);
            if (hotbarIndex >= 0)
            {
                HotbarButtons[hotbarIndex].OnInteract();
            }
            else if (cmd.RegexMatch(@"^\w\d{,2}$"))
            {
                int xpos = "abcdefghijklmnopqrstuvwxyz".IndexOf(cmd[0]);
                int ypos = int.Parse(cmd.Skip(1).Join(""));
                if (xpos >= _factory.Width || ypos == 0 || ypos > _factory.Height)
                {
                    yield return "sendtochaterror Invalid command.";
                    yield break;
                }

                KMSelectable button = FieldButtons[xpos + (_factory.Height - ypos) * _factory.Width];
                if (!button.enabled)
                {
                    yield return "sendtochaterror Could not press " + cmd.ToUpper() + ".";
                    yield break;
                }

                yield return "solve";
                yield return "strike";
                button.OnInteract();
            }
            else
            {
                yield return "sendtochaterror Invalid command.";
                yield break;
            }

            yield return new WaitForSeconds(0.2f);
        }
    }

    IEnumerator TwitchHandleForcedSolve()
    {
        if (_solved)
            yield break;

        yield return null;

        while (_factory == null)
            yield return true;

        FactoryGeneratorStation targetStation = null;
        for (int i = 0; i < _factory.Width; i++)
        {
            for (int j = 0; j < _factory.Height; j++)
            {
                FactoryStation station = _factory.Get(new int[] { i, j });
                if (station == null || !(station is FactoryGeneratorStation) || ((FactoryGeneratorStation)station).Material != Materials[1])
                    continue;
                targetStation = (FactoryGeneratorStation)station;
            }
            if (targetStation != null)
                break;
        }

        bool delay = true;
        if (_hotbarState != 7)
        {
            HotbarButtons[8].OnInteract();
            yield return new WaitForSeconds(0.1f);
        }
        HotbarButtons[8].OnInteract();
        Action<bool, bool> delayWipe = (_1, _2) => { delay = false; };
        _factory.OnCleanup += delayWipe;
        yield return new WaitForSeconds(0.1f);
        while (_placementOrientation != targetStation.Direction)
        {
            HotbarButtons[7].OnInteract();
            yield return new WaitForSeconds(0.1f);
        }
        while (delay)
            yield return true;
        _factory.OnCleanup -= delayWipe;

        int[] xvec = new int[][] { new int[] { 1, 0 }, new int[] { 0, -1 }, new int[] { -1, 0 }, new int[] { 0, 1 } }[targetStation.Direction];
        int[] yvec = new int[][] { new int[] { 0, 1 }, new int[] { 1, 0 }, new int[] { 0, -1 }, new int[] { -1, 0 } }[targetStation.Direction];

        Action<int, int> press = (xmul, ymul) =>
        {
            FieldButtons[(targetStation.OccupiedCoordinates[0][0] + xmul * xvec[0] + ymul * yvec[0]) + (targetStation.OccupiedCoordinates[0][1] + xmul * xvec[1] + ymul * yvec[1]) * _factory.Width].OnInteract();
        };
        //inserters
        HotbarButtons[4].OnInteract();
        yield return new WaitForSeconds(0.1f);
        press(0, 2);
        yield return new WaitForSeconds(0.1f);
        press(1, 2);
        yield return new WaitForSeconds(0.1f);
        press(0, 4);
        yield return new WaitForSeconds(0.1f);
        //rotate
        HotbarButtons[7].OnInteract();
        yield return new WaitForSeconds(0.1f);
        //assembler
        HotbarButtons[5].OnInteract();
        yield return new WaitForSeconds(0.1f);
        press(0, 3);
        yield return new WaitForSeconds(0.1f);
        //belts
        HotbarButtons[0].OnInteract();
        yield return new WaitForSeconds(0.1f);
        press(0, 1);
        yield return new WaitForSeconds(0.1f);
        press(1, 1);
        yield return new WaitForSeconds(0.1f);
        //receptacle
        HotbarButtons[6].OnInteract();
        yield return new WaitForSeconds(0.1f);
        press(0, 5);
        _progress = _goalProgress - 1;
        while (!_solved)
            yield return true;
    }
}
