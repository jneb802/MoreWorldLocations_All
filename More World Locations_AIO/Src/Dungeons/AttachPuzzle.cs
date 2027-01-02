using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jotunn;
using UnityEngine;
using Random = UnityEngine.Random;

namespace More_World_Locations_AIO.Dungeons;

public class AttachPuzzle : MonoBehaviour
{
    private const string InitializedKey = "BFD_puzzleInitialized";
    private const string SolutionKey = "BFD_puzzleSolution";
    private const int DefaultPuzzleStandCount = 8;

    // The space behind the door, measured from the door in BFD_Modular8_Puzzle.
    private const float SecretRoomDepth = 8.5f;
    private const float SecretRoomHalfWidth = 4f;
    private const float SecretRoomHeight = 6f;
    private const string PuzzleDoorPrefabName = "BFD_PuzzleSecretDoor";
    private const string DungeonGeneratorPrefabName = "DG_BlackForestDungeon";
    private const string SolutionRoomName = "BFD_Modular12_Solution";

    private readonly List<PuzzleTarget> puzzleItemStandList = new();
    private readonly List<PuzzleTarget> puzzleSolutionPickableList = new();
    private readonly List<int> puzzleSolution = new();
    private bool solutionRoomMissing;
    private bool isReady;
    private bool warnedIncomplete;

    public int countPuzzleStands = DefaultPuzzleStandCount;
    public Door? targetDoor;
    public Switch? puzzleSwitch;
    public string solutionItemName = "SurtlingCore";
    public ZNetView? zNetView;

    private void Awake()
    {
        zNetView = GetComponent<ZNetView>();
        puzzleSwitch = GetComponentInChildren<Switch>();
        if (puzzleSwitch != null)
        {
            puzzleSwitch.m_onUse = OnSwitchUse;
        }
    }

    private void Start()
    {
        StartCoroutine(RunPuzzle());
    }

    // For a player who joined, the stands, cores and door arrive after the lever. The solution
    // arrives when the owner of the lever has made it. So look again until everything is there.
    private IEnumerator RunPuzzle()
    {
        while (ZNetScene.instance == null || !ZNetScene.instance.IsAreaReady(transform.position))
        {
            yield return null;
        }

        WaitForSeconds wait = new(1f);
        for (int tries = 0; ; tries++)
        {
            if (!isReady)
            {
                TryInitialize(logIncomplete: tries >= 10);
            }

            LetPlayerOut();
            yield return wait;
        }
    }

    private bool TryInitialize(bool logIncomplete)
    {
        if (zNetView == null || !zNetView.IsValid())
        {
            return false;
        }

        RebuildSceneReferences();

        // A dungeon generated before RequiredRoomPlacement can have no solution room.
        // Its puzzle then uses the fixed solution from GenerateSolution.
        solutionRoomMissing = puzzleSolutionPickableList.Count == 0 && IsSolutionRoomMissing();
        if (puzzleItemStandList.Count != countPuzzleStands
            || (!solutionRoomMissing && puzzleSolutionPickableList.Count != countPuzzleStands)
            || targetDoor == null
            || !EnsureSolutionLoaded())
        {
            if (logIncomplete && !warnedIncomplete)
            {
                warnedIncomplete = true;
                More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning(
                    $"AttachPuzzle: incomplete puzzle setup in dungeon at {transform.position}. " +
                    $"stands={puzzleItemStandList.Count}/{countPuzzleStands}, " +
                    $"pickables={puzzleSolutionPickableList.Count}/{countPuzzleStands}, " +
                    $"door={(targetDoor != null)}, solution={puzzleSolution.Count == countPuzzleStands}");
            }

            return false;
        }

        if (zNetView.IsOwner())
        {
            ApplyPickableStateToMatchSolution();
            zNetView.GetZDO().Set(InitializedKey, true);
        }

        isReady = true;
        return true;
    }

    // The door had no collision in old versions, so a saved player can stand in the closed secret room.
    private void LetPlayerOut()
    {
        Player player = Player.m_localPlayer;
        if (player == null || targetDoor == null || !targetDoor.m_nview.IsValid()
            || targetDoor.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0)
        {
            return;
        }

        Transform door = targetDoor.transform;
        Vector3 offset = player.transform.position - door.position;
        float behind = Vector3.Dot(offset, door.forward);
        if (behind > 1f && behind < SecretRoomDepth
            && Mathf.Abs(Vector3.Dot(offset, door.right)) < SecretRoomHalfWidth
            && offset.y > -1f && offset.y < SecretRoomHeight)
        {
            targetDoor.Open(Vector3.forward);
        }
    }

    private void RebuildSceneReferences()
    {
        puzzleItemStandList.Clear();
        puzzleSolutionPickableList.Clear();

        // A dungeon generated before the room placement limit worked can hold more than one puzzle
        // room or solution room. Use the stands and door nearest to this lever, and the pickables
        // of the solution room nearest to it.
        CollectPuzzleTargets("_PuzzleStand", puzzleItemStandList, transform.position);
        Vector3 solutionAnchor = FindNearestGameObjectInSector("0_PuzzlePickable", transform.position)?.transform.position
                                 ?? transform.position;
        CollectPuzzleTargets("_PuzzlePickable", puzzleSolutionPickableList, solutionAnchor);

        targetDoor = FindNearestGameObjectInSector(PuzzleDoorPrefabName, transform.position)?.GetComponent<Door>();
    }

    private void CollectPuzzleTargets(string suffix, List<PuzzleTarget> targets, Vector3 anchor)
    {
        for (int i = 0; i < countPuzzleStands; i++)
        {
            GameObject? puzzleObject = FindNearestGameObjectInSector($"{i}{suffix}", anchor);
            if (puzzleObject == null)
            {
                continue;
            }

            targets.Add(new PuzzleTarget
            {
                GameObject = puzzleObject,
                Position = i
            });
        }

        targets.Sort((left, right) => left.Position.CompareTo(right.Position));
    }

    private bool EnsureSolutionLoaded()
    {
        if (zNetView == null || zNetView.GetZDO() == null)
        {
            return false;
        }

        // The pattern belongs to the solution room. An old dungeon can hold two puzzle rooms that
        // share one solution room, and both levers must use the pattern that the players see.
        ZNetView? hintView = puzzleSolutionPickableList.FirstOrDefault()?.GameObject.GetComponent<ZNetView>();
        if (hintView != null && TryLoadSolution(hintView.GetZDO()))
        {
            PersistSolution();
            return true;
        }

        if (!TryLoadSolution(zNetView.GetZDO()))
        {
            bool wasInitialized = zNetView.GetZDO().GetBool(InitializedKey, false);
            if (!wasInitialized || !TryBuildSolutionFromPickables())
            {
                if (!zNetView.IsOwner())
                {
                    return false;
                }

                GenerateSolution();
            }
        }

        PersistSolution();
        if (hintView != null && zNetView.IsOwner())
        {
            hintView.ClaimOwnership();
            hintView.GetZDO().Set(SolutionKey, SerializeSolution());
        }

        return true;
    }

    private bool TryLoadSolution(ZDO? zdo)
    {
        string serialized = zdo?.GetString(SolutionKey, "") ?? "";
        if (serialized.Length != countPuzzleStands || serialized.Any(value => value != '0' && value != '1'))
        {
            return false;
        }

        puzzleSolution.Clear();
        puzzleSolution.AddRange(serialized.Select(value => value - '0'));
        return true;
    }

    private bool TryBuildSolutionFromPickables()
    {
        if (puzzleSolutionPickableList.Count != countPuzzleStands)
        {
            return false;
        }

        puzzleSolution.Clear();
        for (int i = 0; i < countPuzzleStands; i++)
        {
            puzzleSolution.Add(0);
        }

        bool foundPickable = false;

        foreach (PuzzleTarget puzzleTarget in puzzleSolutionPickableList)
        {
            Pickable pickable = puzzleTarget.GameObject.GetComponent<Pickable>();
            if (pickable == null)
            {
                continue;
            }

            foundPickable = true;
            puzzleSolution[puzzleTarget.Position] = pickable.GetPicked() ? 0 : 1;
        }

        return foundPickable;
    }

    private void GenerateSolution()
    {
        puzzleSolution.Clear();

        // Without a solution room there is no pattern to copy: every stand needs a core.
        int defaultValue = solutionRoomMissing ? 1 : 0;
        for (int i = 0; i < countPuzzleStands; i++)
        {
            puzzleSolution.Add(defaultValue);
        }

        foreach (PuzzleTarget puzzleTarget in puzzleSolutionPickableList)
        {
            puzzleSolution[puzzleTarget.Position] = Random.Range(0, 2);
        }

        More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogDebug(
            $"AttachPuzzle: generated solution {SerializeSolution()} for dungeon at {transform.position}");
    }

    private void PersistSolution()
    {
        if (zNetView == null || zNetView.GetZDO() == null)
        {
            return;
        }

        if (!zNetView.IsOwner() || puzzleSolution.Count != countPuzzleStands)
        {
            return;
        }

        zNetView.GetZDO().Set(SolutionKey, SerializeSolution());
    }

    // Shows the pattern again, also when a player took the cores. Each core gives an item only once.
    private void ApplyPickableStateToMatchSolution()
    {
        foreach (PuzzleTarget puzzleTarget in puzzleSolutionPickableList)
        {
            Pickable pickable = puzzleTarget.GameObject.GetComponent<Pickable>();
            ZNetView? view = puzzleTarget.GameObject.GetComponent<ZNetView>();
            bool shouldBePicked = puzzleSolution[puzzleTarget.Position] == 0;
            if (pickable == null || view == null || !view.IsValid() || pickable.GetPicked() == shouldBePicked)
            {
                continue;
            }

            view.ClaimOwnership();
            if (!shouldBePicked)
            {
                view.GetZDO().Set(PuzzleHintCore.TakenKey, true);
            }

            view.InvokeRPC(ZNetView.Everybody, "RPC_SetPicked", shouldBePicked);
        }
    }

    public bool OnSwitchUse(Switch caller, Humanoid user, ItemDrop.ItemData item)
    {
        if (!isReady && !TryInitialize(logIncomplete: false))
        {
            return false;
        }

        if (CheckSolution())
        {
            targetDoor?.Open(Vector3.forward);
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogDebug(
                $"AttachPuzzle: solved puzzle in dungeon at {transform.position}");
            return true;
        }

        More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogDebug(
            $"AttachPuzzle: incorrect puzzle solution in dungeon at {transform.position}");
        return false;
    }

    public bool CheckSolution()
    {
        if (puzzleSolution.Count != countPuzzleStands || targetDoor == null)
        {
            return false;
        }

        List<int> providedSolution = Enumerable.Repeat(0, countPuzzleStands).ToList();

        foreach (PuzzleTarget puzzleTarget in puzzleItemStandList)
        {
            ItemStand itemStand = puzzleTarget.GameObject.GetComponent<ItemStand>();
            if (itemStand == null)
            {
                continue;
            }

            providedSolution[puzzleTarget.Position] =
                itemStand.GetAttachedItem() == solutionItemName.GetStableHashCode() ? 1 : 0;
        }

        // The puzzle room and the solution room turn independently in 90 degree steps, so the
        // solution ring can be turned against the stand ring. Accept the pattern in any of the
        // four turns: a quarter turn moves each position by a quarter of the ring.
        int quarterTurn = countPuzzleStands / 4;
        for (int shift = 0; shift < countPuzzleStands; shift += quarterTurn)
        {
            if (MatchesWithShift(providedSolution, shift))
            {
                return true;
            }
        }

        return false;
    }

    private bool MatchesWithShift(List<int> providedSolution, int shift)
    {
        for (int i = 0; i < countPuzzleStands; i++)
        {
            if (providedSolution[(i + shift) % countPuzzleStands] != puzzleSolution[i])
            {
                return false;
            }
        }

        return true;
    }

    // Reads the room list that DungeonGenerator.Save writes: count, then hash, position and rotation per room.
    private bool IsSolutionRoomMissing()
    {
        ZDO? generator = FindZdosInSector(DungeonGeneratorPrefabName, transform.position).FirstOrDefault();
        if (generator == null || !generator.GetByteArray(ZDOVars.s_roomData, out byte[] roomData))
        {
            return false;
        }

        int solutionRoomHash = SolutionRoomName.GetStableHashCode();
        using BinaryReader reader = new(new MemoryStream(roomData));
        int roomCount = reader.ReadInt32();
        for (int i = 0; i < roomCount; i++)
        {
            if (reader.ReadInt32() == solutionRoomHash)
            {
                return false;
            }

            reader.ReadVector3();
            reader.ReadQuaternion();
        }

        return true;
    }

    private static GameObject? FindNearestGameObjectInSector(string prefabName, Vector3 position)
    {
        GameObject? nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (ZDO zdo in FindZdosInSector(prefabName, position))
        {
            GameObject? instance = ZNetScene.instance?.FindInstance(zdo)?.gameObject;
            if (instance == null)
            {
                continue;
            }

            float distance = Vector3.Distance(instance.transform.position, position);
            if (distance < nearestDistance)
            {
                nearest = instance;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private static IEnumerable<ZDO> FindZdosInSector(string prefabName, Vector3 position)
    {
        int prefabHash = prefabName.GetStableHashCode();

        Vector2s sector = ZoneSystem.GetZone(position);
        ZoneSystem.SectorIndex sectorIndex = ZoneSystem.SectorToIndex(sector);

        if (sectorIndex.Sector >= ZDOMan.instance.m_objectsBySector.Length)
        {
            return Enumerable.Empty<ZDO>();
        }

        List<ZDO>? sectorList = ZDOMan.instance.m_objectsBySector[(int)sectorIndex.Sector];
        if (sectorList == null)
        {
            return Enumerable.Empty<ZDO>();
        }

        return sectorList.Where(zdo => zdo.GetPrefab() == prefabHash);
    }

    private string SerializeSolution()
    {
        return new string(puzzleSolution.Select(value => value == 0 ? '0' : '1').ToArray());
    }

    private sealed class PuzzleTarget
    {
        public GameObject GameObject = null!;
        public int Position;
    }
}

// A core in the Underground Ruins solution room. The puzzle shows the pattern again each time the
// dungeon loads. A core that a player already took is then only a picture of the pattern: its
// colliders are off, so nobody can pick it up a second time.
public class PuzzleHintCore : MonoBehaviour
{
    public const string TakenKey = "BFD_puzzleCoreTaken";

    private ZNetView? view;
    private Pickable? pickable;
    private Collider[] colliders = System.Array.Empty<Collider>();

    private void Awake()
    {
        view = GetComponent<ZNetView>();
        pickable = GetComponent<Pickable>();
        colliders = GetComponentsInChildren<Collider>(true);
        InvokeRepeating(nameof(Refresh), 0f, 1f);
    }

    private void Refresh()
    {
        if (view == null || pickable == null || !view.IsValid())
        {
            return;
        }

        ZDO zdo = view.GetZDO();

        // The call that changes the pattern can arrive before this core does.
        bool picked = zdo.GetBool(ZDOVars.s_picked, pickable.m_defaultPicked);
        if (!view.IsOwner() && pickable.GetPicked() != picked)
        {
            pickable.SetPicked(picked);
        }

        bool canTake = !zdo.GetBool(TakenKey, false);
        foreach (Collider item in colliders.Where(item => item != null && item.enabled != canTake))
        {
            item.enabled = canTake;
        }
    }
}
