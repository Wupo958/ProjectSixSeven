using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CutsceneCamera : MonoBehaviour
{
    [SerializeField] private float renderDepth = 100f;

    private Camera view;

    public Pose CurrentPose
    {
        get
        {
            return new Pose(transform.position, transform.rotation);
        }
    }

    private void Awake()
    {
        view = GetComponent<Camera>();
        view.depth = renderDepth;
        view.enabled = false;
    }

    public void Show(Pose pose)
    {
        MoveTo(pose);
        view.enabled = true;
    }

    public void Show(Pose pose, float fieldOfView)
    {
        view.fieldOfView = fieldOfView;
        Show(pose);
    }

    public void Hide()
    {
        view.enabled = false;
    }

    public void MoveTo(Pose pose)
    {
        transform.SetPositionAndRotation(pose.position, pose.rotation);
    }

    public float FieldOfView
    {
        get
        {
            return view.fieldOfView;
        }
    }

    public void MoveBetween(Pose from, Pose to, float progress)
    {
        float eased = Eased(progress);
        Vector3 position = Vector3.Lerp(from.position, to.position, eased);
        Quaternion rotation = Quaternion.Slerp(from.rotation, to.rotation, eased);
        transform.SetPositionAndRotation(position, rotation);
    }

    public void BlendFieldOfView(float from, float to, float progress)
    {
        view.fieldOfView = Mathf.Lerp(from, to, Eased(progress));
    }

    private float Eased(float progress)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
    }
}
