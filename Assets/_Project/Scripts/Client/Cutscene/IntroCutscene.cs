using System.Collections;
using UnityEngine;

public class IntroCutscene : Cutscene
{
    [SerializeField] private Vector3 trainShotOffset = new Vector3(-22f, 9f, -28f);
    [SerializeField] private float trainShotAimHeight = 2f;

    [SerializeField] private float holdDuration = 1.5f;
    [SerializeField] private float flyDuration = 2.5f;

    public override CutsceneId Id
    {
        get
        {
            return CutsceneId.Intro;
        }
    }

    public override bool IsSkippable
    {
        get
        {
            return false;
        }
    }

    public override bool ReturnsToPlayer
    {
        get
        {
            return true;
        }
    }

    public override IEnumerator Play(CutsceneCamera cutsceneCamera)
    {
        while (!IsTrainReady)
        {
            yield return null;
        }

        cutsceneCamera.Show(ExteriorShot());
        yield return Hold(cutsceneCamera, ExteriorShot, holdDuration);

        while (!HasLocalPlayer)
        {
            cutsceneCamera.MoveTo(ExteriorShot());
            yield return null;
        }

        yield return FlyIntoPlayer(cutsceneCamera);
    }

    private IEnumerator FlyIntoPlayer(CutsceneCamera cutsceneCamera)
    {
        float startFieldOfView = cutsceneCamera.FieldOfView;
        float elapsed = 0f;
        while (elapsed < flyDuration)
        {
            float progress = elapsed / flyDuration;
            cutsceneCamera.MoveBetween(ExteriorShot(), LocalPlayerView(), progress);
            cutsceneCamera.BlendFieldOfView(startFieldOfView, LocalPlayerFieldOfView(), progress);
            elapsed += Time.deltaTime;
            yield return null;
        }

        cutsceneCamera.MoveTo(LocalPlayerView());
        cutsceneCamera.BlendFieldOfView(startFieldOfView, LocalPlayerFieldOfView(), 1f);
    }

    private Pose ExteriorShot()
    {
        return TrainShot(trainShotOffset, trainShotAimHeight);
    }
}
