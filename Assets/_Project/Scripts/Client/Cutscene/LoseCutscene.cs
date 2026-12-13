using System.Collections;
using UnityEngine;

public class LoseCutscene : Cutscene
{
    [SerializeField] private Vector3 trainShotOffset = new Vector3(24f, 12f, -30f);
    [SerializeField] private float trainShotAimHeight = 1f;

    [SerializeField] private float flyDuration = 2f;
    [SerializeField] private float holdDuration = 3f;

    public override CutsceneId Id
    {
        get
        {
            return CutsceneId.Lose;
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
            yield return Fly(cutsceneCamera, LocalPlayerView, ExteriorShot, flyDuration);
        }
        else
        {
            cutsceneCamera.Show(ExteriorShot());
        }

        yield return Hold(cutsceneCamera, ExteriorShot, holdDuration);
    }

    private Pose ExteriorShot()
    {
        return TrainShot(trainShotOffset, trainShotAimHeight);
    }
}
