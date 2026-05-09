using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ContinentDeformer : MonoBehaviour
{
    [Header("UI設定")]
    public TextMeshProUGUI countryNameText;

    [Header("国の設定")]
    [Range(2, 50)]
    public int numberOfCountries = 20;

    [Range(0f, 20f)]
    public float minCapitalDistance = 8.0f;

    [Range(1, 10)]
    public int minContinentSize = 1; // 1にすると削除されにくくなります

    public Material countryMaterial;

    [Header("リトライ設定（自動再生成）")]
    public int minCountryCount = 40; // この数を下回ったら作り直す
    public int maxRetries = 10;      // 無限ループ防止
    private int _currentRetry = 0;

    [Header("境界線の設定")]
    [Range(0f, 5.0f)]
    public float borderThickness = 1.0f;
    public Color borderColor = new Color(0.1f, 0.1f, 0.1f, 1f);
    [Range(0f, 1f)]
    public float borderDepth = 0.3f;

    [Header("海を渡る難易度")]
    [Range(1, 100)]
    public int waterCrossingCost = 30;

    [Header("地図のリアルさ")]
    [Range(1, 8)]
    public int octaves = 6;
    [Range(0f, 1f)]
    public float persistence = 0.5f;
    public float lacunarity = 2.0f;

    [Header("大陸の品質")]
    [Range(10, 800)]
    public int resolution = 255;
    public float planeSize = 50f;

    [Header("ゴミ掃除設定")]
    [Range(0, 1000)]
    public int minLandPixelCount = 50; // 下げると土地が残りやすくなります

    [Header("大陸の形")]
    public float heightPower = 10.0f;
    [Range(0.1f, 1.5f)]
    public float islandSize = 0.7f;
    [Range(1.0f, 10.0f)]
    public float coastlineSharpness = 4.0f;

    [Header("色の設定")]
    public Gradient terrainGradient;

    [Header("ノイズ設定")]
    public float noiseScale = 8.0f;
    public bool randomizeSeed = true;
    public int seed = 0;
    public Vector2 offset;

    private const float CUT_LEVEL = 1.0f;

    private List<GameObject> generatedCountries = new List<GameObject>();

    struct GridPoint { public float height; public int ownerCountryIndex; public bool isLand; }

    struct PathNode : System.IComparable<PathNode>
    {
        public int x, z;
        public float distance;
        public int countryIndex;
        public int CompareTo(PathNode other) { return distance.CompareTo(other.distance); }
    }

    class CountryMeshData
    {
        public List<Vector3> vertices = new List<Vector3>();
        public List<int> triangles = new List<int>();
        public List<Color> colors = new List<Color>();
        public List<Vector2> uvs = new List<Vector2>();
    }

    void Start()
    {
        _currentRetry = 0;
        GenerateCountries();
    }

    // 安全にオブジェクトを削除する関数
    void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
#if UNITY_EDITOR
            EditorApplication.delayCall += () =>
            {
                if (obj != null) Undo.DestroyObjectImmediate(obj);
            };
#else
            DestroyImmediate(obj);
#endif
        }
    }

    [ContextMenu("国を生成・分割")]
    public void GenerateCountries()
    {
        // --- 1. お掃除 ---
        if (GetComponent<MeshFilter>() != null) GetComponent<MeshFilter>().sharedMesh = null;
        if (GetComponent<MeshCollider>() != null) GetComponent<MeshCollider>().sharedMesh = null;

        for (int i = generatedCountries.Count - 1; i >= 0; i--)
        {
            if (generatedCountries[i] != null) SafeDestroy(generatedCountries[i]);
        }
        generatedCountries.Clear();
        var children = new List<GameObject>();
        foreach (Transform child in transform) children.Add(child.gameObject);
        children.ForEach(child => SafeDestroy(child));


        // --- 2. シード値の決定 ---
        if (Application.isPlaying)
        {
            if (GameData.MapSeed != -1 && _currentRetry == 0) seed = GameData.MapSeed;
            else if (randomizeSeed) seed = Random.Range(-100000, 100000);
        }
        else
        {
            if (randomizeSeed) seed = Random.Range(-100000, 100000);
        }
        System.Random prng = new System.Random(seed);


        // --- 3. グリッドとノイズ計算 ---
        Vector2[] octaveOffsets = new Vector2[octaves];
        for (int i = 0; i < octaves; i++)
        {
            octaveOffsets[i] = new Vector2(prng.Next(-100000, 100000) + offset.x, prng.Next(-100000, 100000) + offset.y);
        }

        float maxRadius = planeSize * 0.5f * islandSize;
        GridPoint[,] gridMap = new GridPoint[resolution + 1, resolution + 1];

        for (int z = 0; z <= resolution; z++)
        {
            for (int x = 0; x <= resolution; x++)
            {
                float xPos = ((float)x / resolution - 0.5f) * planeSize;
                float zPos = ((float)z / resolution - 0.5f) * planeSize;

                float h = GetNoiseHeight(xPos, zPos, octaveOffsets, maxRadius);
                bool land = h > CUT_LEVEL + 0.001f;
                float finalH = Mathf.Max(CUT_LEVEL, h);

                gridMap[x, z] = new GridPoint { height = finalH, isLand = land, ownerCountryIndex = -1 };
            }
        }

        // ノイズ段階でのゴミ掃除
        RemoveTinyLandmasses(gridMap);

        List<Vector2Int> validLandCoords = new List<Vector2Int>();
        for (int z = 0; z <= resolution; z++)
        {
            for (int x = 0; x <= resolution; x++)
            {
                if (gridMap[x, z].isLand) validLandCoords.Add(new Vector2Int(x, z));
            }
        }

        if (validLandCoords.Count < numberOfCountries)
        {
            Debug.LogWarning("陸地不足のため再生成します...");
            HandleRetry();
            return;
        }

        // 外海（Ocean）を特定
        bool[,] isOcean = IdentifyOcean(gridMap);


        // --- 4. 首都決定と領土拡大 ---
        List<Vector2Int> capitals = new List<Vector2Int>();
        var shuffledLand = validLandCoords.OrderBy(a => prng.Next()).ToList();

        foreach (var candidate in shuffledLand)
        {
            bool isFarEnough = true;
            foreach (var existing in capitals)
            {
                float dist = Vector2.Distance(new Vector2(candidate.x, candidate.y), new Vector2(existing.x, existing.y));
                float gridMinDist = minCapitalDistance * (resolution / planeSize);
                if (dist < gridMinDist) { isFarEnough = false; break; }
            }
            if (isFarEnough) { capitals.Add(candidate); if (capitals.Count >= numberOfCountries) break; }
        }

        int actualCountryCount = capitals.Count;
        float[,] distMap = new float[resolution + 1, resolution + 1];
        for (int x = 0; x <= resolution; x++) for (int z = 0; z <= resolution; z++) distMap[x, z] = float.MaxValue;

        BinaryHeap openHeap = new BinaryHeap(resolution * resolution);
        for (int i = 0; i < actualCountryCount; i++)
        {
            Vector2Int pos = capitals[i];
            distMap[pos.x, pos.y] = 0;
            gridMap[pos.x, pos.y].ownerCountryIndex = i;
            openHeap.Push(new PathNode { x = pos.x, z = pos.y, distance = 0, countryIndex = i });
        }

        int[] dx = { 0, 0, -1, 1 };
        int[] dz = { 1, -1, 0, 0 };

        while (openHeap.Count > 0)
        {
            PathNode current = openHeap.Pop();
            if (current.distance > distMap[current.x, current.z]) continue;

            for (int i = 0; i < 4; i++)
            {
                int nx = current.x + dx[i];
                int nz = current.z + dz[i];
                if (nx < 0 || nx > resolution || nz < 0 || nz > resolution) continue;

                float moveCost = (gridMap[current.x, current.z].isLand && gridMap[nx, nz].isLand) ? 1f : waterCrossingCost;
                float newDist = current.distance + moveCost;

                if (newDist < distMap[nx, nz])
                {
                    distMap[nx, nz] = newDist;
                    gridMap[nx, nz].ownerCountryIndex = current.countryIndex;
                    openHeap.Push(new PathNode { x = nx, z = nz, distance = newDist, countryIndex = current.countryIndex });
                }
            }
        }


        // --- 5. メッシュ構築 & 隣接・沿岸・湖畔データの収集 ---
        CountryMeshData[] countryMeshes = new CountryMeshData[actualCountryCount];
        for (int i = 0; i < actualCountryCount; i++) countryMeshes[i] = new CountryMeshData();

        HashSet<int>[] countryAdjacency = new HashSet<int>[actualCountryCount];
        bool[] isCountryCoastal = new bool[actualCountryCount];
        bool[] isCountryLakeside = new bool[actualCountryCount]; // ★湖畔判定
        for (int i = 0; i < actualCountryCount; i++) countryAdjacency[i] = new HashSet<int>();

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int owner = gridMap[x, z].ownerCountryIndex;
                if (owner == -1) continue;

                int[] checkX = { x + 1, x - 1, x, x };
                int[] checkZ = { z, z, z + 1, z - 1 };
                bool myLand = gridMap[x, z].isLand;

                for (int n = 0; n < 4; n++)
                {
                    int cx = checkX[n];
                    int cz = checkZ[n];

                    // マップ外なら確実に外海
                    if (cx < 0 || cx > resolution || cz < 0 || cz > resolution)
                    {
                        if (myLand) isCountryCoastal[owner] = true;
                        continue;
                    }

                    // 隣が「水」の場合
                    if (!gridMap[cx, cz].isLand)
                    {
                        if (myLand)
                        {
                            if (isOcean[cx, cz]) isCountryCoastal[owner] = true; // 外海
                            else isCountryLakeside[owner] = true; // 湖畔
                        }
                    }

                    // 隣が「別の国」の場合
                    int neighborOwner = gridMap[cx, cz].ownerCountryIndex;
                    if (neighborOwner != -1 && neighborOwner != owner)
                    {
                        if (myLand && gridMap[cx, cz].isLand) countryAdjacency[owner].Add(neighborOwner);
                    }
                }

                // メッシュ構築
                bool isBorder = false;
                if (x < resolution - 1 && gridMap[x + 1, z].ownerCountryIndex != -1 && gridMap[x + 1, z].ownerCountryIndex != owner) isBorder = true;
                if (z < resolution - 1 && gridMap[x, z + 1].ownerCountryIndex != -1 && gridMap[x, z + 1].ownerCountryIndex != owner) isBorder = true;
                if (x > 0 && gridMap[x - 1, z].ownerCountryIndex != -1 && gridMap[x - 1, z].ownerCountryIndex != owner) isBorder = true;
                if (z > 0 && gridMap[x, z - 1].ownerCountryIndex != -1 && gridMap[x, z - 1].ownerCountryIndex != owner) isBorder = true;

                Vector3[] quadVertices = new Vector3[4];
                Color[] quadColors = new Color[4];
                Vector2[] quadUVs = new Vector2[4];
                bool hasLand = false;
                int[] offsetsX = { 0, 1, 0, 1 };
                int[] offsetsZ = { 0, 0, 1, 1 };

                for (int k = 0; k < 4; k++)
                {
                    int vx = x + offsetsX[k];
                    int vz = z + offsetsZ[k];
                    float xPos = ((float)vx / resolution - 0.5f) * planeSize;
                    float zPos = ((float)vz / resolution - 0.5f) * planeSize;
                    GridPoint pt = gridMap[vx, vz];
                    float h = pt.height;

                    if (isBorder && h > CUT_LEVEL) h = Mathf.Max(CUT_LEVEL, h - borderDepth);
                    if (h > CUT_LEVEL + 0.001f) hasLand = true;

                    quadVertices[k] = new Vector3(xPos, h, zPos);
                    quadUVs[k] = new Vector2((float)vx / resolution, (float)vz / resolution);
                    if (isBorder) quadColors[k] = borderColor;
                    else quadColors[k] = terrainGradient.Evaluate(Mathf.InverseLerp(CUT_LEVEL, heightPower * 0.8f, h));
                }

                if (!hasLand) continue;
                var targetMesh = countryMeshes[owner];
                int vertStartIndex = targetMesh.vertices.Count;
                targetMesh.vertices.AddRange(quadVertices);
                targetMesh.colors.AddRange(quadColors);
                targetMesh.uvs.AddRange(quadUVs);
                targetMesh.triangles.Add(vertStartIndex + 0);
                targetMesh.triangles.Add(vertStartIndex + 2);
                targetMesh.triangles.Add(vertStartIndex + 1);
                targetMesh.triangles.Add(vertStartIndex + 2);
                targetMesh.triangles.Add(vertStartIndex + 3);
                targetMesh.triangles.Add(vertStartIndex + 1);
            }
        }


        // --- 6. オブジェクト生成 ---
        CountryBehavior[] behaviors = new CountryBehavior[actualCountryCount];

        for (int i = 0; i < actualCountryCount; i++)
        {
            var data = countryMeshes[i];
            if (data.vertices.Count == 0) continue;

            string countryName = $"Country {i + 1}";
            GameObject countryObj = new GameObject(countryName);
            countryObj.transform.parent = this.transform;
            countryObj.transform.localPosition = Vector3.zero;
            countryObj.tag = "Player";

            MeshFilter mf = countryObj.AddComponent<MeshFilter>();
            MeshRenderer mr = countryObj.AddComponent<MeshRenderer>();
            MeshCollider mc = countryObj.AddComponent<MeshCollider>();
            CountryBehavior behavior = countryObj.AddComponent<CountryBehavior>();

            behavior.myCountryName = countryName;
            behavior.uiText = countryNameText;
            behavior.countryID = i;
            behavior.stepFromStart = -1;
            behavior.stageSeed = prng.Next(-1000000, 1000000);
            behavior.isCoastal = isCountryCoastal[i];
            behavior.isLakeside = isCountryLakeside[i]; // ★湖畔データを渡す
            behavior.dominantColor = CalculateDominantColor(data.colors);

            behaviors[i] = behavior;

#if UNITY_EDITOR
            if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(countryObj, "Generate Country");
#endif

            Material mat;
            if (countryMaterial != null) mat = new Material(countryMaterial);
            else mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Lit"));
            mat.hideFlags = HideFlags.None;
            mr.sharedMaterial = mat;

            Mesh mesh = new Mesh();
            mesh.name = countryName + " Mesh";
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = data.vertices.ToArray();
            mesh.triangles = data.triangles.ToArray();
            mesh.colors = data.colors.ToArray();
            mesh.uv = data.uvs.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            mf.sharedMesh = mesh;
            mc.sharedMesh = mesh;
            generatedCountries.Add(countryObj);
        }


        // --- 7. 隣接リストの接続・掃除・ゲーム状態の反映 ---
        var validBehaviors = behaviors.Where(b => b != null).ToList();

        // 7-1. 隣接リスト構築
        for (int i = 0; i < actualCountryCount; i++)
        {
            if (behaviors[i] == null) continue;
            foreach (int neighborIndex in countryAdjacency[i])
            {
                if (behaviors[neighborIndex] != null)
                {
                    behaviors[i].neighbors.Add(behaviors[neighborIndex]);
                }
            }
        }

        // 7-2. 大陸サイズ計算 & 小島削除
        CalculateContinentSizes(validBehaviors);
        RemoveSmallIslands(validBehaviors);

        // 削除後に再計算
        CalculateContinentSizes(validBehaviors);

        // 数チェック & リトライ
        if (validBehaviors.Count < minCountryCount)
        {
            Debug.LogWarning($"国の数が足りません ({validBehaviors.Count}/{minCountryCount})。再生成します... ({_currentRetry + 1}/{maxRetries})");
            HandleRetry();
            return;
        }

        // --- 成功！ ---
        _currentRetry = 0;
        Debug.Log($"生成成功！ 国の数: {validBehaviors.Count}");

        ConnectIslands(validBehaviors, capitals);
        ApplyGameDataState(validBehaviors);
    }

    void HandleRetry()
    {
        if (_currentRetry < maxRetries)
        {
            _currentRetry++;
            this.seed = Random.Range(-100000, 100000);
#if UNITY_EDITOR
            if (!Application.isPlaying) EditorApplication.delayCall += GenerateCountries;
            else GenerateCountries();
#else
            GenerateCountries();
#endif
        }
        else
        {
            Debug.LogError($"最大リトライ回数({maxRetries})に達しました。設定を見直してください。");
            _currentRetry = 0;
        }
    }

    void RemoveSmallIslands(List<CountryBehavior> countries)
    {
        List<CountryBehavior> toRemove = new List<CountryBehavior>();
        foreach (var c in countries)
        {
            if (c.continentSize < minContinentSize) toRemove.Add(c);
        }
        if (toRemove.Count == 0) return;

        foreach (var c in toRemove)
        {
            countries.Remove(c);
            SafeDestroy(c.gameObject);
        }
        for (int i = 0; i < countries.Count; i++)
        {
            countries[i].countryID = i;
            countries[i].myCountryName = $"Country {i + 1}";
        }
    }

    void RemoveTinyLandmasses(GridPoint[,] gridMap)
    {
        bool[,] visited = new bool[resolution + 1, resolution + 1];
        List<List<Vector2Int>> islands = new List<List<Vector2Int>>();
        int[] dx = { 0, 0, -1, 1 };
        int[] dy = { 1, -1, 0, 0 };

        for (int x = 0; x <= resolution; x++)
        {
            for (int z = 0; z <= resolution; z++)
            {
                if (gridMap[x, z].isLand && !visited[x, z])
                {
                    List<Vector2Int> currentIsland = new List<Vector2Int>();
                    Queue<Vector2Int> q = new Queue<Vector2Int>();
                    q.Enqueue(new Vector2Int(x, z));
                    visited[x, z] = true;
                    currentIsland.Add(new Vector2Int(x, z));

                    while (q.Count > 0)
                    {
                        Vector2Int p = q.Dequeue();
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = p.x + dx[k];
                            int ny = p.y + dy[k];
                            if (nx < 0 || nx > resolution || ny < 0 || ny > resolution) continue;
                            if (gridMap[nx, ny].isLand && !visited[nx, ny])
                            {
                                visited[nx, ny] = true;
                                currentIsland.Add(new Vector2Int(nx, ny));
                                q.Enqueue(new Vector2Int(nx, ny));
                            }
                        }
                    }
                    islands.Add(currentIsland);
                }
            }
        }

        foreach (var island in islands)
        {
            if (island.Count < minLandPixelCount)
            {
                foreach (var p in island)
                {
                    gridMap[p.x, p.y].isLand = false;
                    gridMap[p.x, p.y].height = CUT_LEVEL - 0.1f;
                }
            }
        }
    }

    bool[,] IdentifyOcean(GridPoint[,] gridMap)
    {
        bool[,] isOcean = new bool[resolution + 1, resolution + 1];
        Queue<Vector2Int> q = new Queue<Vector2Int>();
        for (int i = 0; i <= resolution; i++)
        {
            if (!gridMap[i, 0].isLand) { isOcean[i, 0] = true; q.Enqueue(new Vector2Int(i, 0)); }
            if (!gridMap[i, resolution].isLand) { isOcean[i, resolution] = true; q.Enqueue(new Vector2Int(i, resolution)); }
            if (!gridMap[0, i].isLand) { isOcean[0, i] = true; q.Enqueue(new Vector2Int(0, i)); }
            if (!gridMap[resolution, i].isLand) { isOcean[resolution, i] = true; q.Enqueue(new Vector2Int(resolution, i)); }
        }
        int[] dx = { 0, 0, -1, 1 };
        int[] dy = { 1, -1, 0, 0 };
        while (q.Count > 0)
        {
            Vector2Int current = q.Dequeue();
            for (int k = 0; k < 4; k++)
            {
                int nx = current.x + dx[k];
                int ny = current.y + dy[k];
                if (nx < 0 || nx > resolution || ny < 0 || ny > resolution) continue;
                if (!gridMap[nx, ny].isLand && !isOcean[nx, ny])
                {
                    isOcean[nx, ny] = true;
                    q.Enqueue(new Vector2Int(nx, ny));
                }
            }
        }
        return isOcean;
    }

    void CalculateContinentSizes(List<CountryBehavior> countries)
    {
        foreach (var c in countries) c.continentSize = 0;
        foreach (var c in countries)
        {
            if (c.continentSize > 0) continue;
            List<CountryBehavior> continent = new List<CountryBehavior>();
            Queue<CountryBehavior> q = new Queue<CountryBehavior>();
            q.Enqueue(c);
            continent.Add(c);
            c.continentSize = -1;
            while (q.Count > 0)
            {
                var curr = q.Dequeue();
                foreach (var n in curr.neighbors)
                {
                    if (n.continentSize == 0)
                    {
                        n.continentSize = -1;
                        continent.Add(n);
                        q.Enqueue(n);
                    }
                }
            }
            int count = continent.Count;
            foreach (var member in continent) member.continentSize = count;
        }
    }

    void ConnectIslands(List<CountryBehavior> countries, List<Vector2Int> capitals)
    {
        List<List<CountryBehavior>> groups = new List<List<CountryBehavior>>();
        HashSet<CountryBehavior> visited = new HashSet<CountryBehavior>();
        foreach (var c in countries)
        {
            if (visited.Contains(c)) continue;
            List<CountryBehavior> currentGroup = new List<CountryBehavior>();
            Queue<CountryBehavior> q = new Queue<CountryBehavior>();
            q.Enqueue(c);
            visited.Add(c);
            currentGroup.Add(c);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                foreach (var n in cur.neighbors)
                {
                    if (!visited.Contains(n)) { visited.Add(n); currentGroup.Add(n); q.Enqueue(n); }
                }
            }
            groups.Add(currentGroup);
        }
        if (groups.Count <= 1) return;
        groups.Sort((a, b) => b.Count.CompareTo(a.Count));
        var mainContinent = groups[0];
        for (int i = 1; i < groups.Count; i++)
        {
            var islandGroup = groups[i];
            CountryBehavior bestIsland = null;
            CountryBehavior bestMain = null;
            float minDistance = float.MaxValue;
            foreach (var island in islandGroup)
            {
                foreach (var main in mainContinent)
                {
                    Vector2 posIsland = capitals[island.countryID];
                    Vector2 posMain = capitals[main.countryID];
                    float d = Vector2.Distance(posIsland, posMain);
                    if (d < minDistance) { minDistance = d; bestIsland = island; bestMain = main; }
                }
            }
            if (bestIsland != null && bestMain != null)
            {
                bestIsland.neighbors.Add(bestMain);
                bestMain.neighbors.Add(bestIsland);
            }
        }
    }

    void ApplyGameDataState(List<CountryBehavior> countries)
    {
        bool isNewGame = (GameData.MapSeed == -1);
        CountryBehavior startNode = null;

        if (isNewGame)
        {
            GameData.MapSeed = this.seed;
            var coastals = countries.Where(c => c.isCoastal).ToList();
            if (coastals.Count > 0)
            {
                int minNeighborCount = coastals.Min(c => c.neighbors.Count);
                var candidates = coastals.Where(c => c.neighbors.Count == minNeighborCount).ToList();
                startNode = candidates[Random.Range(0, candidates.Count)];
                GameData.StartCountryID = startNode.countryID;
            }
            if (startNode != null) CalculateDifficultySteps(startNode, countries);
            if (startNode != null)
            {
                int maxContSize = countries.Max(c => c.continentSize);
                var bossCandidates = countries.Where(c => c.continentSize == maxContSize && c.isCoastal && c.stepFromStart > 0).ToList();
                if (bossCandidates.Count == 0) bossCandidates = countries.Where(c => c.continentSize == maxContSize && c.stepFromStart > 0).ToList();
                if (bossCandidates.Count > 0)
                {
                    int maxLevel = bossCandidates.Max(c => c.stepFromStart);
                    var furthestGroup = bossCandidates.Where(c => c.stepFromStart == maxLevel).ToList();
                    int minBossNeighbors = furthestGroup.Min(c => c.neighbors.Count);
                    var finalCandidates = furthestGroup.Where(c => c.neighbors.Count == minBossNeighbors).ToList();
                    CountryBehavior bossNode = finalCandidates[Random.Range(0, finalCandidates.Count)];
                    GameData.BossCountryID = bossNode.countryID;
                    Debug.Log($"魔王城決定: {bossNode.myCountryName}");
                }
            }
            GameData.CountryOwnership.Clear();
            foreach (var c in countries)
            {
                bool isStart = (c == startNode);
                GameData.CountryOwnership[c.countryID] = isStart;
            }
        }
        else
        {
            if (GameData.StartCountryID != -1) startNode = countries.FirstOrDefault(c => c.countryID == GameData.StartCountryID);
            if (GameData.IsStageCleared && GameData.TargetCountryID != -1)
            {
                if (GameData.CountryOwnership.ContainsKey(GameData.TargetCountryID)) GameData.CountryOwnership[GameData.TargetCountryID] = true;
                GameData.IsStageCleared = false;
                GameData.TargetCountryID = -1;
            }
            if (startNode != null) CalculateDifficultySteps(startNode, countries);
        }
        foreach (var c in countries)
        {
            if (GameData.CountryOwnership.ContainsKey(c.countryID)) c.isPlayer = GameData.CountryOwnership[c.countryID];
            if (GameData.BossCountryID != -1 && c.countryID == GameData.BossCountryID) c.isBoss = true;
            c.UpdateColor();
        }
    }

    void CalculateDifficultySteps(CountryBehavior startNode, List<CountryBehavior> allCountries)
    {
        foreach (var c in allCountries) c.stepFromStart = -1;
        Queue<CountryBehavior> q = new Queue<CountryBehavior>();
        startNode.stepFromStart = 0;
        q.Enqueue(startNode);
        while (q.Count > 0)
        {
            var current = q.Dequeue();
            int nextStep = current.stepFromStart + 1;
            foreach (var neighbor in current.neighbors)
            {
                if (neighbor.stepFromStart == -1)
                {
                    neighbor.stepFromStart = nextStep;
                    q.Enqueue(neighbor);
                }
            }
        }
    }

    Color CalculateDominantColor(List<Color> colors)
    {
        if (colors == null || colors.Count == 0) return Color.white;
        Dictionary<Vector3Int, int> colorCounts = new Dictionary<Vector3Int, int>();
        Dictionary<Vector3Int, Color> representativeColors = new Dictionary<Vector3Int, Color>();
        foreach (var c in colors)
        {
            int r = Mathf.RoundToInt(c.r * 10);
            int g = Mathf.RoundToInt(c.g * 10);
            int b = Mathf.RoundToInt(c.b * 10);
            Vector3Int key = new Vector3Int(r, g, b);
            if (colorCounts.ContainsKey(key)) colorCounts[key]++;
            else
            {
                colorCounts[key] = 1;
                representativeColors[key] = c;
            }
        }
        Vector3Int maxKey = Vector3Int.zero;
        int maxCount = -1;
        foreach (var kvp in colorCounts) { if (kvp.Value > maxCount) { maxCount = kvp.Value; maxKey = kvp.Key; } }
        return representativeColors.ContainsKey(maxKey) ? representativeColors[maxKey] : Color.white;
    }

    float GetNoiseHeight(float x, float z, Vector2[] offsets, float maxRadius)
    {
        float amplitude = 1;
        float frequency = 1;
        float noiseHeight = 0;
        for (int j = 0; j < octaves; j++)
        {
            float sampleX = (x / planeSize) * noiseScale * frequency + offsets[j].x;
            float sampleY = (z / planeSize) * noiseScale * frequency + offsets[j].y;
            noiseHeight += (Mathf.PerlinNoise(sampleX, sampleY) * 2 - 1) * amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }
        float noise01 = (noiseHeight + 1) * 0.5f;
        float dist = Vector2.Distance(new Vector2(x, z), Vector2.zero);
        float baseInput = 1.0f - (dist / maxRadius);
        float noisePush = noise01 * 0.9f;
        float maskInput = Mathf.Clamp01(baseInput + noisePush);
        float mask = Mathf.Pow(maskInput, coastlineSharpness);
        return noise01 * mask * heightPower;
    }

    class BinaryHeap
    {
        PathNode[] _heap;
        int _count;
        public int Count => _count;
        public BinaryHeap(int capacity) { _heap = new PathNode[capacity]; _count = 0; }
        public void Push(PathNode item) { if (_count == _heap.Length) System.Array.Resize(ref _heap, _count * 2); _heap[_count] = item; HeapifyUp(_count); _count++; }
        public PathNode Pop() { PathNode first = _heap[0]; _count--; _heap[0] = _heap[_count]; HeapifyDown(0); return first; }
        void HeapifyUp(int index) { while (index > 0) { int parent = (index - 1) / 2; if (_heap[index].CompareTo(_heap[parent]) >= 0) break; Swap(index, parent); index = parent; } }
        void HeapifyDown(int index) { while (true) { int left = index * 2 + 1; if (left >= _count) break; int right = left + 1; int min = left; if (right < _count && _heap[right].CompareTo(_heap[left]) < 0) min = right; if (_heap[index].CompareTo(_heap[min]) <= 0) break; Swap(index, min); index = min; } }
        void Swap(int a, int b) { PathNode temp = _heap[a]; _heap[a] = _heap[b]; _heap[b] = temp; }
    }
}