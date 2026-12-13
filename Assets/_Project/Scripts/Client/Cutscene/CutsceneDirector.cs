using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class CutsceneDirector : NetworkBehaviour
{
    public static CutsceneDirector Instance { get; private set; }

    [SerializeField] private CutsceneCamera cutsceneCamera;

    private Dictionary<CutsceneId, Cutscene> cutscenes = new Dictionary<CutsceneId, Cutscene>();
    private Cutscene current;
    private Coroutine playback;
    private Action onEndingFinished;
    private InputAction skipAction;
    private bool isWaitingForSceneChange;

    public static bool IsPlaying
    {
        get
        {
            return Instance != null && (Instance.current != null || Instance.isWaitingForSceneChange);
        }
    }

    private void Awake()
    {
        foreach (Cutscene cutscene in GetComponentsInChildren<Cutscene>(true))
        {
            cutscenes.Add(cutscene.Id, cutscene);
        }

        skipAction = GameInput.Get("SkipCutscene");
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;
        Play(CutsceneId.Intro);
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (!IsServer || current == null || !current.IsSkippable)
        {
            return;
        }

        if (skipAction.WasPressedThisFrame())
        {
            SkipRpc();
        }
    }

    public void PlayForAll(CutsceneId id, Action onFinishedOnServer)
    {
        if (!IsServer || onEndingFinished != null)
        {
            return;
        }

        onEndingFinished = onFinishedOnServer;
        PlayRpc(id);
    }

    [Rpc(SendTo.Everyone)]
    private void PlayRpc(CutsceneId id)
    {
        Play(id);
    }

    [Rpc(SendTo.Everyone)]
    private void SkipRpc()
    {
        if (current == null || !current.IsSkippable)
        {
            return;
        }

        StopCoroutine(playback);
        Finish();
    }

    private void Play(CutsceneId id)
    {
        if (current != null)
        {
            StopCoroutine(playback);
        }

        current = cutscenes[id];
        playback = StartCoroutine(Run(current));
    }

    private IEnumerator Run(Cutscene cutscene)
    {
        yield return cutscene.Play(cutsceneCamera);
        Finish();
    }

    private void Finish()
    {
        if (current.ReturnsToPlayer)
        {
            cutsceneCamera.Hide();
        }
        else
        {
            isWaitingForSceneChange = true;
        }

        current = null;

        if (IsServer && onEndingFinished != null)
        {
            onEndingFinished();
        }
    }
}
