using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class NPCMovementRestoreTests
{
    private readonly List<UnityEngine.Object> createdObjects = new();

    [TearDown]
    public void TearDown()
    {
        for (int index = createdObjects.Count - 1; index >= 0; index--)
        {
            if (createdObjects[index] != null)
                UnityEngine.Object.DestroyImmediate(createdObjects[index]);
        }

        createdObjects.Clear();
    }

    [Test]
    public void CompletedMovementStep_PlacesEveryNpcAtItsRouteDestination()
    {
        NPC guevara = CreateNpcWithRoute(
            "test_restore_guevara",
            "leave_group",
            new Vector2(7f, -3f));
        NPC victorina = CreateNpcWithRoute(
            "test_restore_victorina",
            "arrive_at_party",
            new Vector2(-2f, 11f));

        GameObject stepObject = Track(new GameObject("Completed NPC Movement Step"));
        NPCMovementMissionStep step = stepObject.AddComponent<NPCMovementMissionStep>();
        SetMovementTargets(
            step,
            ("test_restore_guevara", "leave_group"),
            ("test_restore_victorina", "arrive_at_party"));

        Assert.That(step.ApplyCompletedWorldState(), Is.True);
        Assert.That(
            guevara.GetComponent<Rigidbody2D>().position,
            Is.EqualTo(new Vector2(7f, -3f)));
        Assert.That(
            victorina.GetComponent<Rigidbody2D>().position,
            Is.EqualTo(new Vector2(-2f, 11f)));
    }

    [Test]
    public void CompletedMovementStep_AppliesRouteArrivalFacing()
    {
        NPC npc = CreateNpcWithRoute(
            "test_restore_facing",
            "enter_room",
            new Vector2(3f, 4f),
            NPCFacingDirection.North);
        NPCMover mover = npc.GetComponent<NPCMover>();
        NPCFixedRoute route = npc.GetComponent<NPCFixedRoute>();

        Assert.That(mover.RestingFacing, Is.EqualTo(Vector2.down));
        Assert.That(route.TryApplyCompletedRoute("enter_room"), Is.True);
        Assert.That(mover.RestingFacing, Is.EqualTo(Vector2.up));
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.up));
    }

    [Test]
    public void CompletedDoorRoute_RestoresAtNpcLandingPoint()
    {
        NPC npc = CreateNpcWithRoute("test_door_departure", "leave", new Vector2(3f, 4f));
        NPCFixedRoute route = npc.GetComponent<NPCFixedRoute>();
        Transform doorEntrance = GetPrivateField<Transform[]>(GetOnlyRouteDefinition(route), "routePoints")[0];
        NPCDoorRoutePoint doorPoint = doorEntrance.gameObject.AddComponent<NPCDoorRoutePoint>();

        GameObject doorObject = Track(new GameObject("Door"));
        doorObject.AddComponent<BoxCollider2D>();
        TeleportDoor door = doorObject.AddComponent<TeleportDoor>();
        SetPrivateField(doorPoint, "door", door);

        GameObject landing = Track(new GameObject("NPC Landing"));
        landing.transform.position = new Vector3(20f, 9f);
        SetPrivateField(door, "npcDestination", landing.transform);

        Assert.That(route.TryApplyCompletedRoute("leave"), Is.True);
        Assert.That(npc.GetComponent<Rigidbody2D>().position, Is.EqualTo((Vector2)landing.transform.position));
    }

    [Test]
    public void SavedBackgroundRoute_ResumesAtSavedPositionAndNextPoint()
    {
        NPC npc = CreateNpcWithRoute("test_saved_departure", "leave", new Vector2(2f, 3f));
        NPCFixedRoute route = npc.GetComponent<NPCFixedRoute>();
        NPCMover mover = npc.GetComponent<NPCMover>();
        Rigidbody2D body = npc.GetComponent<Rigidbody2D>();
        GameObject nextPoint = Track(new GameObject("Next Point"));
        nextPoint.transform.position = new Vector3(7f, 9f);

        object definition = GetOnlyRouteDefinition(route);
        Transform firstPoint = GetPrivateField<Transform[]>(definition, "routePoints")[0];
        SetPrivateField(definition, "routePoints", new[] { firstPoint, nextPoint.transform });

        Assert.That(route.TryBeginRoute("leave"), Is.True);
        Assert.That(route.TryDisableInteractionUntilRouteCompletes(), Is.True);
        InvokePrivate(route, "HandleArrived");
        Vector2 savedPosition = new(5f, 6f);
        body.position = savedPosition;

        ChapterSaveData chapter = new();
        chapter.activeNpcRoutes.Add(route.CaptureProgress());
        ChapterSaveData reloadedChapter = JsonUtility.FromJson<ChapterSaveData>(JsonUtility.ToJson(chapter));

        // Save loading restores completed mission steps before resuming active routes.
        Assert.That(route.TryApplyCompletedRoute("leave"), Is.True);
        Assert.That(route.TryRestoreProgress(reloadedChapter.activeNpcRoutes[0]), Is.True);
        Assert.That(body.position, Is.EqualTo(savedPosition));
        Assert.That(mover.Destination, Is.SameAs(nextPoint.transform));
        Assert.That(npc.IsInteractionEnabled, Is.False);

        int completions = 0;
        route.RouteCompleted += () => completions++;
        InvokePrivate(route, "HandleArrived");

        Assert.That(route.IsFollowingRoute, Is.False);
        Assert.That(npc.IsInteractionEnabled, Is.True);
        Assert.That(completions, Is.EqualTo(1));
        Assert.That(route.CaptureProgress(), Is.Null);
    }

    [Test]
    public void WaitingMovementStep_RestoresArrivedNpcWhileOtherNpcKeepsMoving()
    {
        NPC arrived = CreateNpcWithRoute("test_arrived_guest", "enter", new Vector2(2f, 3f));
        NPC walking = CreateNpcWithRoute("test_walking_guest", "enter", new Vector2(7f, 6f));
        NPCFixedRoute arrivedRoute = arrived.GetComponent<NPCFixedRoute>();
        NPCFixedRoute walkingRoute = walking.GetComponent<NPCFixedRoute>();
        NPCMovementMissionStep firstStep = Track(new GameObject("First Movement Step"))
            .AddComponent<NPCMovementMissionStep>();
        SetMovementTargets(firstStep, (arrived.NpcID, "enter"), (walking.NpcID, "enter"));
        firstStep.Initialize("test_group_movement", 0);

        InvokePrivate(arrivedRoute, "HandleArrived");
        MissionStepProgressSaveData savedProgress = firstStep.CaptureProgress();
        Assert.That(savedProgress.completedTargetIds, Is.EqualTo(new[] { arrived.NpcID }));

        InvokePrivate(firstStep, "OnDisable");
        walkingRoute.CancelRoute();
        NPCMovementMissionStep reloadedStep = Track(new GameObject("Reloaded Movement Step"))
            .AddComponent<NPCMovementMissionStep>();
        SetMovementTargets(reloadedStep, (arrived.NpcID, "enter"), (walking.NpcID, "enter"));
        reloadedStep.Initialize("test_group_movement", 0, savedProgress);

        Assert.That(arrivedRoute.IsFollowingRoute, Is.False);
        Assert.That(arrived.GetComponent<Rigidbody2D>().position, Is.EqualTo(new Vector2(2f, 3f)));
        Assert.That(arrived.IsInteractionEnabled, Is.True);
        Assert.That(walkingRoute.IsFollowingRoute, Is.True);
        Assert.That(walking.IsInteractionEnabled, Is.False);
    }

    private static object GetOnlyRouteDefinition(NPCFixedRoute route)
    {
        return GetPrivateField<Array>(route, "routes").GetValue(0);
    }

    [Test]
    public void DepartedWaypoint_IsNoLongerAnOccupiedRoomExit()
    {
        NPCWaypoint exit = CreateWaypoint("Exit", Vector2.zero);
        NPCWaypoint next = CreateWaypoint("Next", Vector2.right * 4f);
        SetPrivateField(exit, "neighbours", new[] { next });
        NPCMover mover = CreateNetworkPatrol(exit, out NPCPatrol patrol);
        InvokePrivate(mover, "FixedUpdate");

        Assert.That(mover.Destination, Is.SameAs(next.transform));
        mover.GetComponent<Rigidbody2D>().position = Vector2.right;
        Assert.That(patrol.CurrentNetworkWaypoint, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void BlockedMidSegment_ReturnsToJunctionBeforeChoosingAnotherEdge(bool hasAlternative)
    {
        NPCWaypoint junction = CreateWaypoint("Junction", Vector2.zero);
        NPCWaypoint end = CreateWaypoint("End", Vector2.right * 4f);
        NPCWaypoint branch = CreateWaypoint("Branch", Vector2.up * 3f);
        SetPrivateField(junction, "neighbours", new[] { end });
        NPCMover mover = CreateNetworkPatrol(junction, out NPCPatrol patrol);
        InvokePrivate(mover, "FixedUpdate");
        Assert.That(mover.Destination, Is.SameAs(end.transform));

        if (hasAlternative)
            SetPrivateField(junction, "neighbours", new[] { end, branch });

        Rigidbody2D body = mover.GetComponent<Rigidbody2D>();
        body.position = Vector2.right;
        GameObject blocker = Track(new GameObject("Player blocking the edge"));
        blocker.transform.position = new Vector2(1.24f, 0f);
        blocker.AddComponent<CircleCollider2D>().radius = 0.1f;
        Physics2D.SyncTransforms();
        InvokePrivate(mover, "FixedUpdate");
        Assert.That(mover.Destination, Is.SameAs(junction.transform));

        body.position = (Vector2)junction.transform.position;
        InvokePrivate(mover, "FixedUpdate");
        if (hasAlternative)
        {
            Assert.That(mover.Destination, Is.SameAs(branch.transform));
            return;
        }

        Assert.That(mover.HasDestination, Is.False);
        Assert.That(patrol.CurrentNetworkWaypoint, Is.SameAs(junction));
        blocker.SetActive(false);
        InvokePrivate(patrol, "AdvancePatrol");
        Assert.That(mover.Destination, Is.SameAs(end.transform));
    }

    private NPCWaypoint CreateWaypoint(string pointName, Vector2 position)
    {
        GameObject point = Track(new GameObject(pointName));
        point.transform.position = position;
        return point.AddComponent<NPCWaypoint>();
    }

    [Test]
    public void TouchingPlayer_CanRetreatAlongIncomingSegment()
    {
        NPCWaypoint ahead = CreateWaypoint("Ahead", Vector2.right);
        NPCWaypoint behind = CreateWaypoint("Behind", Vector2.left);
        NPCMover mover = CreateNetworkPatrol(ahead, out _);
        GameObject blocker = Track(new GameObject("Player in contact"));
        blocker.transform.position = new Vector2(.19f, 0f);
        blocker.AddComponent<CircleCollider2D>().radius = .1f;
        Physics2D.SyncTransforms();

        Assert.That(mover.IsSegmentBlocked(ahead.transform), Is.True);
        Assert.That(mover.IsSegmentBlocked(behind.transform), Is.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void OrderedPatrol_ReversesAtBlockedNeighbourWithoutSkippingIt(bool pingPong)
    {
        NPCWaypoint a = CreateWaypoint("A", Vector2.zero);
        NPCWaypoint b = CreateWaypoint("B", Vector2.right * 2f);
        NPCWaypoint c = CreateWaypoint("C", (Vector2.right + Vector2.up) * 2f);
        NPCMover mover = CreateNetworkPatrol(a, out NPCPatrol patrol);
        SetPrivateField(patrol, "useWaypointNetwork", false);
        SetPrivateField(patrol, "pingPongPatrol", pingPong);
        SetPrivateField(patrol, "waypoints", new[] { a.transform, null, b.transform, c.transform });
        patrol.BeginPatrol();
        InvokePrivate(mover, "FixedUpdate");
        Assert.That(mover.Destination, Is.SameAs(b.transform));

        GameObject blocker = Track(new GameObject("Blocked next segment"));
        blocker.transform.position = Vector2.Lerp(b.transform.position, c.transform.position, .5f);
        blocker.AddComponent<CircleCollider2D>().radius = .1f;
        mover.GetComponent<Rigidbody2D>().position = b.transform.position;
        Physics2D.SyncTransforms();
        InvokePrivate(mover, "FixedUpdate");
        Assert.That(mover.Destination, Is.SameAs(a.transform));
    }

    private NPCMover CreateNetworkPatrol(NPCWaypoint start, out NPCPatrol patrol)
    {
        GameObject npc = Track(new GameObject("Patrolling NPC"));
        npc.AddComponent<CircleCollider2D>().radius = 0.1f;
        NPCMover mover = InitializeMover(npc);
        SetPrivateField(mover, "blockedNoticeDelay", 0f);
        patrol = npc.AddComponent<NPCPatrol>();
        SetPrivateField(patrol, "useWaypointNetwork", true);
        SetPrivateField(patrol, "waitAtWaypoint", 0f);
        InvokePrivate(patrol, "Awake");
        InvokePrivate(patrol, "OnEnable");
        patrol.BeginPatrolAt(start);
        return mover;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DiagonalPatrol_BlockedOnEitherLegRetracesTheWalkedPath(bool pastCorner)
    {
        NPCWaypoint origin = CreateWaypoint("Junction", Vector2.zero);
        NPCWaypoint end = CreateWaypoint("Across the room", Vector2.right * 4f);
        SetPrivateField(origin, "neighbours", new[] { end });
        NPCMover mover = CreateNetworkPatrol(origin, out _);
        SetPrivateField(mover, "isometricMovementOnly", true);
        Rigidbody2D body = mover.GetComponent<Rigidbody2D>();
        InvokePrivate(mover, "FixedUpdate"); // Arrive at the junction and start the edge.
        Vector2 corner = GetPrivateField<Vector2>(mover, "isometricCorner");
        Vector2 outward = corner.normalized;
        Vector2 onward = ((Vector2)end.transform.position - corner).normalized;
        Assert.That(Vector2.Angle(outward, Vector2.right), Is.EqualTo(30f).Within(0.01f));
        Assert.That(Vector2.Angle(onward, Vector2.right), Is.EqualTo(30f).Within(0.01f));
        Vector2 heading = pastCorner ? onward : outward;
        if (pastCorner)
        {
            body.position = corner;
            InvokePrivate(mover, "FixedUpdate");
        }
        body.position = pastCorner ? corner + heading * .5f : heading * .5f;
        InvokePrivate(mover, "FixedUpdate");
        Assert.That(Vector2.Angle(body.linearVelocity, heading), Is.LessThan(.05f));

        GameObject blocker = Track(new GameObject("Player"));
        blocker.transform.position = body.position + heading * .24f;
        blocker.AddComponent<CircleCollider2D>().radius = .1f;
        Physics2D.SyncTransforms();
        InvokePrivate(mover, "FixedUpdate");
        Assert.That(mover.Destination, Is.SameAs(origin.transform));
        InvokePrivate(mover, "FixedUpdate");
        Assert.That(body.linearVelocity.magnitude, Is.GreaterThan(0f));
        Assert.That(Vector2.Angle(body.linearVelocity, -heading), Is.LessThan(.05f));
        if (pastCorner)
        {
            body.position = corner;
            InvokePrivate(mover, "FixedUpdate");
            InvokePrivate(mover, "FixedUpdate");
            Assert.That(Vector2.Angle(body.linearVelocity, -outward), Is.LessThan(.05f));
        }
    }

    [Test]
    public void DiagonalPatrol_SweepsBothWalkedLegsAndUsesSameCornerInReverse()
    {
        NPCWaypoint origin = CreateWaypoint("Origin", Vector2.zero);
        NPCWaypoint end = CreateWaypoint("End", Vector2.right * 4f);
        NPCMover mover = CreateNetworkPatrol(origin, out _);
        SetPrivateField(mover, "isometricMovementOnly", true);
        mover.MoveAlongPatrolSegment(end.transform);
        Vector2 corner = GetPrivateField<Vector2>(mover, "isometricCorner");
        GameObject blocker = Track(new GameObject("Blocker"));
        blocker.AddComponent<CircleCollider2D>().radius = .1f;
        blocker.transform.position = Vector2.right * 2f;
        Physics2D.SyncTransforms();
        Assert.That(mover.IsSegmentBlocked(end.transform), Is.False);
        blocker.transform.position = Vector2.Lerp(corner, end.transform.position, .5f);
        Physics2D.SyncTransforms();
        Assert.That(mover.IsSegmentBlocked(end.transform), Is.True);
        mover.GetComponent<Rigidbody2D>().position = end.transform.position;
        mover.MoveAlongPatrolSegment(origin.transform);
        Assert.That(GetPrivateField<Vector2>(mover, "isometricCorner"), Is.EqualTo(corner));
    }

    [Test]
    public void FinishedFixedRoute_AppliesRouteArrivalFacing()
    {
        NPC npc = CreateNpcWithRoute(
            "test_finished_facing",
            "cross_room",
            new Vector2(5f, 2f),
            NPCFacingDirection.West);
        NPCFixedRoute route = npc.GetComponent<NPCFixedRoute>();
        NPCMover mover = npc.GetComponent<NPCMover>();

        Assert.That(route.TryBeginRoute("cross_room"), Is.True);
        InvokePrivate(route, "CompleteRoute");

        Assert.That(route.IsFollowingRoute, Is.False);
        Assert.That(mover.RestingFacing, Is.EqualTo(Vector2.left));
    }

    [Test]
    public void NearbyPlayer_OverridesIdleFacingButRestoresItOnExit()
    {
        GameObject npcObject = Track(new GameObject("Facing NPC"));
        NPCMover mover = InitializeMover(npcObject);
        GameObject player = Track(new GameObject("Player"));
        player.transform.position = new Vector3(2f, 0f, 0f);

        mover.SetRestingFacing(NPCFacingDirection.North);
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.up));

        mover.SetNearbyPlayer(player.transform);
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.right));

        mover.ClearNearbyPlayer(player.transform);
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.up));
    }

    [Test]
    public void DialogueFacing_OverridesWalkingWithoutCancellingDestination()
    {
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animators/Player.controller");
        Assert.That(controller, Is.Not.Null);

        GameObject npcObject = Track(new GameObject("Talking Walking NPC"));
        GameObject rendererObject = Track(new GameObject("Renderer"));
        rendererObject.transform.SetParent(npcObject.transform, false);
        rendererObject.AddComponent<SpriteRenderer>();
        Animator animator = rendererObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        NPCMover mover = InitializeMover(npcObject);

        GameObject destination = Track(new GameObject("Route Destination"));
        destination.transform.position = new Vector3(5f, 0f, 0f);
        GameObject player = Track(new GameObject("Player Feet"));
        player.transform.position = new Vector3(-2f, 0f, 0f);

        mover.MoveDirectlyTo(destination.transform);
        MethodInfo updateAnimation = typeof(NPCMover).GetMethod(
            "UpdateAnimation", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(updateAnimation, Is.Not.Null);
        updateAnimation.Invoke(mover, new object[] { Vector2.right });
        Assert.That(animator.GetBool("isWalking"), Is.True);

        mover.BeginDialogueFacing(player.transform);

        Assert.That(mover.HasDestination, Is.True);
        Assert.That(mover.Destination, Is.EqualTo(destination.transform));
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.left));
        Assert.That(animator.GetBool("isWalking"), Is.False);

        mover.EndDialogueFacing();
        updateAnimation.Invoke(mover, new object[] { Vector2.right });

        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.right));
        Assert.That(animator.GetBool("isWalking"), Is.True);
    }

    [Test]
    public void NearbyPlayer_SlightlyOffCentreInFrontStillFacesSouth()
    {
        GameObject npcObject = Track(new GameObject("Facing NPC"));
        NPCMover mover = InitializeMover(npcObject);
        GameObject player = Track(new GameObject("Player"));
        player.transform.position = new Vector3(0.45f, -0.9f, 0f);

        mover.SetNearbyPlayer(player.transform);

        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.down));
    }

    [Test]
    public void NearbyPlayer_StaysInCurrentDirectionNearSectorBoundary()
    {
        GameObject npcObject = Track(new GameObject("Facing NPC"));
        NPCMover mover = InitializeMover(npcObject);
        GameObject player = Track(new GameObject("Player"));
        player.transform.position = new Vector3(0.5f, 0.75f, 0f);

        mover.SetNearbyPlayer(player.transform);
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.up));

        player.transform.position = new Vector3(0.5f, 0.65f, 0f);
        InvokePrivate(mover, "Update");
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.up));

        player.transform.position = new Vector3(0.85f, 0.5f, 0f);
        InvokePrivate(mover, "Update");
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.one));
    }

    [Test]
    public void WalkingAnimation_UsesOneExactDirectionalClip()
    {
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animators/Player.controller");
        Assert.That(controller, Is.Not.Null);

        GameObject npcObject = Track(new GameObject("Animated NPC"));
        GameObject rendererObject = Track(new GameObject("Renderer"));
        rendererObject.transform.SetParent(npcObject.transform, false);
        SpriteRenderer spriteRenderer = rendererObject.AddComponent<SpriteRenderer>();
        spriteRenderer.flipX = true; // A mirrored scene override used to reverse side-facing sprites.
        Animator animator = rendererObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        NPCMover mover = InitializeMover(npcObject);
        Assert.That(spriteRenderer.flipX, Is.False);

        MethodInfo updateAnimation = typeof(NPCMover).GetMethod(
            "UpdateAnimation", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(updateAnimation, Is.Not.Null);
        updateAnimation.Invoke(mover, new object[] { new Vector2(0.9f, -0.5f) });

        Assert.That(mover.CurrentFacing, Is.EqualTo(new Vector2(1f, -1f)));
        Assert.That(animator.GetBool("isWalking"), Is.True);
        Assert.That(animator.GetFloat("inputX"), Is.EqualTo(1f));
        Assert.That(animator.GetFloat("inputY"), Is.EqualTo(-1f));
        Assert.That(animator.GetFloat("lastInputX"), Is.EqualTo(1f));
        Assert.That(animator.GetFloat("lastInputY"), Is.EqualTo(-1f));

        AnimationClip southEastWalk = AssetDatabase.LoadAssetAtPath<AnimationClip>(
            "Assets/Animators/animations/Ibarra-Walking/PH-walk-SE.anim");
        Assert.That(southEastWalk, Is.Not.Null);
        EditorCurveBinding walkSpriteBinding = AnimationUtility.GetObjectReferenceCurveBindings(southEastWalk)[0];
        Sprite expectedWalkingSprite = AnimationUtility.GetObjectReferenceCurve(southEastWalk, walkSpriteBinding)[0]
            .value as Sprite;
        animator.Update(0f);
        Assert.That(spriteRenderer.sprite, Is.EqualTo(expectedWalkingSprite));
        Assert.That(spriteRenderer.flipX, Is.False);
    }

    [Test]
    public void NearbyPlayer_InFrontSelectsOnlySouthIdleClipAndRestoresDefault()
    {
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animators/Player.controller");
        Assert.That(controller, Is.Not.Null);

        GameObject npcObject = Track(new GameObject("Animated NPC"));
        GameObject rendererObject = Track(new GameObject("Renderer"));
        rendererObject.transform.SetParent(npcObject.transform, false);
        SpriteRenderer spriteRenderer = rendererObject.AddComponent<SpriteRenderer>();
        Animator animator = rendererObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        NPCMover mover = InitializeMover(npcObject);
        mover.SetRestingFacing(NPCFacingDirection.North);

        GameObject player = Track(new GameObject("Player Feet"));
        player.transform.position = new Vector3(0.7f, -0.9f, 0f);
        mover.SetNearbyPlayer(player.transform);

        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.down));
        Assert.That(animator.GetBool("isWalking"), Is.False);
        Assert.That(animator.GetFloat("inputX"), Is.Zero);
        Assert.That(animator.GetFloat("inputY"), Is.EqualTo(-1f));
        Assert.That(animator.GetFloat("lastInputX"), Is.Zero);
        Assert.That(animator.GetFloat("lastInputY"), Is.EqualTo(-1f));

        AnimationClip southIdle = AssetDatabase.LoadAssetAtPath<AnimationClip>(
            "Assets/Animators/animations/Ibarra-Idle/PH-Idle-S.anim");
        Assert.That(southIdle, Is.Not.Null);
        EditorCurveBinding spriteBinding = AnimationUtility.GetObjectReferenceCurveBindings(southIdle)[0];
        Sprite expectedSouthSprite = AnimationUtility.GetObjectReferenceCurve(southIdle, spriteBinding)[0]
            .value as Sprite;
        animator.Update(0f);
        Assert.That(spriteRenderer.sprite, Is.EqualTo(expectedSouthSprite));

        mover.ClearNearbyPlayer(player.transform);
        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.up));
        Assert.That(animator.GetFloat("lastInputY"), Is.EqualTo(1f));
    }

    [TestCase(2f, 0f, 1f, 0f, "E")]
    [TestCase(-2f, 0f, -1f, 0f, "W")]
    [TestCase(1.4f, 0.8f, 1f, 1f, "NE")]
    [TestCase(-1.4f, 0.8f, -1f, 1f, "NW")]
    [TestCase(1.4f, -0.8f, 1f, -1f, "SE")]
    [TestCase(-1.4f, -0.8f, -1f, -1f, "SW")]
    public void NearbyPlayer_OnSideSelectsMatchingIdleSprite(
        float playerX,
        float playerY,
        float facingX,
        float facingY,
        string clipDirection)
    {
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animators/Player.controller");
        Assert.That(controller, Is.Not.Null);

        GameObject npcObject = Track(new GameObject("Animated NPC"));
        GameObject rendererObject = Track(new GameObject("Renderer"));
        rendererObject.transform.SetParent(npcObject.transform, false);
        SpriteRenderer spriteRenderer = rendererObject.AddComponent<SpriteRenderer>();
        spriteRenderer.flipX = true;
        Animator animator = rendererObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        NPCMover mover = InitializeMover(npcObject);
        Assert.That(spriteRenderer.flipX, Is.False);

        GameObject player = Track(new GameObject("Player Feet"));
        player.transform.position = new Vector3(playerX, playerY, 0f);
        mover.SetNearbyPlayer(player.transform);

        Vector2 expectedFacing = new Vector2(facingX, facingY);
        Assert.That(mover.CurrentFacing, Is.EqualTo(expectedFacing));
        Assert.That(animator.GetFloat("inputX"), Is.EqualTo(facingX));
        Assert.That(animator.GetFloat("inputY"), Is.EqualTo(facingY));
        Assert.That(animator.GetFloat("lastInputX"), Is.EqualTo(facingX));
        Assert.That(animator.GetFloat("lastInputY"), Is.EqualTo(facingY));

        AnimationClip expectedClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
            $"Assets/Animators/animations/Ibarra-Idle/PH-Idle-{clipDirection}.anim");
        Assert.That(expectedClip, Is.Not.Null);
        EditorCurveBinding spriteBinding = AnimationUtility.GetObjectReferenceCurveBindings(expectedClip)[0];
        Sprite expectedSprite = AnimationUtility.GetObjectReferenceCurve(expectedClip, spriteBinding)[0]
            .value as Sprite;
        animator.Update(0f);
        Assert.That(spriteRenderer.sprite, Is.EqualTo(expectedSprite));
        Assert.That(spriteRenderer.flipX, Is.False);
    }

    [Test]
    public void InteractionDetector_UsesSpriteFeetInsteadOfOffsetDetectorForFacing()
    {
        GameObject npcObject = Track(new GameObject("Facing NPC"));
        NPCMover mover = InitializeMover(npcObject);
        CircleCollider2D npcCollider = npcObject.AddComponent<CircleCollider2D>();

        GameObject player = Track(new GameObject("Player"));
        player.transform.position = new Vector3(0f, 0.5f, 0f);
        player.AddComponent<Rigidbody2D>();
        GameObject spriteFeet = Track(new GameObject("Sprite Feet"));
        spriteFeet.transform.SetParent(player.transform, false);
        spriteFeet.transform.localPosition = new Vector3(0f, -1f, 0f);
        spriteFeet.AddComponent<Animator>();
        GameObject detectorObject = Track(new GameObject("Offset Detector"));
        detectorObject.transform.SetParent(player.transform, false);
        detectorObject.transform.localPosition = new Vector3(0f, 2f, 0f);
        InteractionDetector detector = detectorObject.AddComponent<InteractionDetector>();
        InvokePrivate(detector, "Awake");

        InvokeTrigger(detector, "OnTriggerEnter2D", npcCollider);

        Assert.That(mover.CurrentFacing, Is.EqualTo(Vector2.down));
    }

    [Test]
    public void StairTrigger_UsesDirectMovementWhileNpcIsOnSlope()
    {
        GameObject stairsObject = Track(new GameObject("Test Stairs"));
        BoxCollider2D stairsCollider = stairsObject.AddComponent<BoxCollider2D>();
        stairsCollider.isTrigger = true;
        StairsTrigger stairs = stairsObject.AddComponent<StairsTrigger>();

        GameObject npcObject = Track(new GameObject("Test NPC"));
        Rigidbody2D body = npcObject.AddComponent<Rigidbody2D>();
        BoxCollider2D npcCollider = npcObject.AddComponent<BoxCollider2D>();
        NPCMover mover = npcObject.AddComponent<NPCMover>();
        SetPrivateField(mover, "body", body);
        SetPrivateField(mover, "isometricMovementOnly", true);

        GameObject destinationObject = Track(new GameObject("Slope Top"));
        destinationObject.transform.position = new Vector3(-3f, 6f, 0f);

        mover.MoveTo(destinationObject.transform);
        Assert.That(GetPrivateField<bool>(mover, "hasIsometricCorner"), Is.True);

        InvokeTrigger(stairs, "OnTriggerEnter2D", npcCollider);
        Assert.That(mover.IsOnSlope, Is.True);
        Assert.That(GetPrivateField<bool>(mover, "hasIsometricCorner"), Is.False);

        InvokeTrigger(stairs, "OnTriggerExit2D", npcCollider);
        Assert.That(mover.IsOnSlope, Is.False);
        Assert.That(GetPrivateField<bool>(mover, "hasIsometricCorner"), Is.True);
    }

    [Test]
    public void BackgroundMovementStep_KeepsInteractionDisabledUntilRouteEnds()
    {
        NPC npc = CreateNpcWithRoute(
            "test_background_movement",
            "walk_away",
            new Vector2(4f, 2f));
        NPCFixedRoute route = npc.GetComponent<NPCFixedRoute>();

        GameObject stepObject = Track(new GameObject("Background NPC Movement Step"));
        NPCMovementMissionStep step = stepObject.AddComponent<NPCMovementMissionStep>();
        SetMovementTargets(step, ("test_background_movement", "walk_away"));
        SetPrivateField(step, "disableInteractionWhileMoving", true);
        SetPrivateField(step, "waitForAllRoutesToFinish", false);

        step.Initialize("test_mission", 0);

        Assert.That(route.IsFollowingRoute, Is.True);
        Assert.That(npc.IsInteractionEnabled, Is.False);

        UnityEngine.Object.DestroyImmediate(stepObject);
        Assert.That(npc.IsInteractionEnabled, Is.False);

        route.CancelRoute();
        Assert.That(npc.IsInteractionEnabled, Is.True);
    }

    private NPC CreateNpcWithRoute(
        string npcId,
        string routeId,
        Vector2 destination,
        NPCFacingDirection? arrivalFacing = null)
    {
        NPCInfoSO npcData = Track(ScriptableObject.CreateInstance<NPCInfoSO>());
        SetPrivateField(npcData, "npcID", npcId);

        GameObject destinationObject = Track(new GameObject($"{npcId} Destination"));
        destinationObject.transform.position = destination;

        GameObject npcObject = Track(new GameObject(npcId));
        npcObject.SetActive(false);
        NPC npc = npcObject.AddComponent<NPC>();
        SetPrivateField(npc, "npcData", npcData);
        NPCFixedRoute route = npcObject.AddComponent<NPCFixedRoute>();
        SetRoute(route, routeId, destinationObject.transform, arrivalFacing);
        InitializeMover(npcObject.GetComponent<NPCMover>());
        InvokePrivate(npc, "Awake");
        InvokePrivate(route, "Awake");
        npcObject.SetActive(true);
        InvokePrivate(npc, "OnEnable");
        InvokePrivate(route, "OnEnable");
        return npc;
    }

    private static NPCMover InitializeMover(GameObject npcObject)
    {
        return InitializeMover(npcObject.AddComponent<NPCMover>());
    }

    private static NPCMover InitializeMover(NPCMover mover)
    {
        // Edit Mode does not invoke ordinary MonoBehaviour Awake callbacks.
        InvokePrivate(mover, "Awake");
        return mover;
    }

    private static void SetRoute(
        NPCFixedRoute route,
        string routeId,
        Transform destination,
        NPCFacingDirection? arrivalFacing = null)
    {
        Type routeType = typeof(NPCFixedRoute).GetNestedType(
            "RouteDefinition",
            BindingFlags.NonPublic);
        Assert.That(routeType, Is.Not.Null);

        object definition = Activator.CreateInstance(routeType);
        SetPrivateField(definition, "routeId", routeId);
        SetPrivateField(definition, "routePoints", new[] { destination });
        if (arrivalFacing.HasValue)
        {
            SetPrivateField(definition, "overrideArrivalFacing", true);
            SetPrivateField(definition, "arrivalFacing", arrivalFacing.Value);
        }

        Array routes = Array.CreateInstance(routeType, 1);
        routes.SetValue(definition, 0);
        SetPrivateField(route, "routes", routes);
    }

    private static void SetMovementTargets(
        NPCMovementMissionStep step,
        params (string npcId, string routeId)[] targetValues)
    {
        Type targetType = typeof(NPCMovementMissionStep).GetNestedType(
            "MovementTarget",
            BindingFlags.NonPublic);
        Assert.That(targetType, Is.Not.Null);

        FieldInfo npcIdField = targetType.GetField(
            "npcId",
            BindingFlags.Instance | BindingFlags.Public);
        FieldInfo routeIdField = targetType.GetField(
            "routeId",
            BindingFlags.Instance | BindingFlags.Public);
        Array targets = Array.CreateInstance(targetType, targetValues.Length);

        for (int index = 0; index < targetValues.Length; index++)
        {
            object target = Activator.CreateInstance(targetType);
            npcIdField.SetValue(target, targetValues[index].npcId);
            routeIdField.SetValue(target, targetValues[index].routeId);
            targets.SetValue(target, index);
        }

        SetPrivateField(step, "movementTargets", targets);
    }

    private T Track<T>(T createdObject) where T : UnityEngine.Object
    {
        createdObjects.Add(createdObject);
        return createdObject;
    }

    private static void InvokeTrigger(object target, string methodName, Collider2D collider)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        method.Invoke(target, new object[] { collider });
    }

    private static void InvokePrivate(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        method.Invoke(target, null);
    }

    private static T GetPrivateField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Could not find field '{fieldName}'.");
        return (T)field.GetValue(target);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Could not find field '{fieldName}'.");
        field.SetValue(target, value);
    }
}
