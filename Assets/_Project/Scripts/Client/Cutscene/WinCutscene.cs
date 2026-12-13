using System.Collections;
using UnityEngine;

public class WinCutscene : Cutscene
{
    [SerializeField] private float orbitRadius = 32f;
    [SerializeField] private float orbitHeight = 12f;
    [SerializeField] private float orbitAimHeight = 2f;
    [SerializeField] private float orbitDegreesPerSecond = 12f;

    [SerializeField] private float flyDuration = 1.5f;
    [SerializeField] private float orbitDuration = 4f;

    private float orbitAngle;

    public override CutsceneId Id
    {
        get
        {
            return CutsceneId.Win;
        }
    }

    public override bool IsSkippable
    {
        get
        {
            return true;
        }
    }

    public override IEnumerator Play(CutsceneCamera cutsceneCamera)
    {
        if (HasLocalPlayer)
        {
            cutsceneCamera.Show(LocalPlayerView(), LocalPlayerFieldOfView());
            orbitAngle = AngleAroundTrain(cutsceneCamera.CurrentPose.position);
            yield return Fly(cutsceneCamera, LocalPlayerView, OrbitShot, flyDuration);
        }
        else
        {
            cutsceneCamera.Show(OrbitShot());
        }

        float elapsed = 0f;
        while (elapsed < orbitDuration)
        {
            orbitAngle += orbitDegreesPerSecond * Time.deltaTime;
            cutsceneCamera.MoveTo(OrbitShot());
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private Pose OrbitShot()
    {
        Vector3 center = Train.position;
        Vector3 around = Quaternion.Euler(0f, orbitAngle, 0f) * Vector3.forward * orbitRadius;
        Vector3 position = center + around + Vector3.up * orbitHeight;
        return LookingAt(position, center + Vector3.up * orbitAimHeight);
    }

    private float AngleAroundTrain(Vector3 position)
    {
        Vector3 fromCenter = position - Train.position;
        return Mathf.Atan2(fromCenter.x, fromCenter.z) * Mathf.Rad2Deg;
    }
}
