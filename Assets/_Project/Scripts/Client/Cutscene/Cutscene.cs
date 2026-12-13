using System;
using System.Collections;
using UnityEngine;

public abstract class Cutscene : MonoBehaviour
{
    public abstract CutsceneId Id { get; }

    public abstract bool IsSkippable { get; }

    public virtual bool ReturnsToPlayer
    {
        get
        {
            return false;
        }
    }

    public abstract IEnumerator Play(CutsceneCamera cutsceneCamera);

    protected bool HasLocalPlayer
    {
        get
        {
            return PlayerHealth.Local != null;
        }
    }

    protected bool IsTrainReady
    {
        get
        {
            return TrainHealth.Instance != null && TrainHealth.Instance.IsBuilt;
        }
    }

    protected Transform Train
    {
        get
        {
            return TrainHealth.Instance.CarryReference;
        }
    }

    protected Pose LocalPlayerView()
    {
        Transform eye = LocalPlayerEye();
        return new Pose(eye.position, eye.rotation);
    }

    protected float LocalPlayerFieldOfView()
    {
        return LocalPlayerEye().GetComponent<Camera>().fieldOfView;
    }

    protected Pose TrainShot(Vector3 offsetInTrainSpace, float aimHeight)
    {
        Vector3 position = Train.position + Train.TransformDirection(offsetInTrainSpace);
        return LookingAt(position, Train.position + Vector3.up * aimHeight);
    }

    protected Pose LookingAt(Vector3 position, Vector3 target)
    {
        return new Pose(position, Quaternion.LookRotation(target - position, Vector3.up));
    }

    protected IEnumerator Fly(CutsceneCamera cutsceneCamera, Func<Pose> from, Func<Pose> to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            cutsceneCamera.MoveBetween(from(), to(), elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        cutsceneCamera.MoveTo(to());
    }

    protected IEnumerator Hold(CutsceneCamera cutsceneCamera, Func<Pose> pose, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            cutsceneCamera.MoveTo(pose());
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private Transform LocalPlayerEye()
    {
        return PlayerHealth.Local.GetComponent<FirstPersonController>().cameraTransform;
    }
}
