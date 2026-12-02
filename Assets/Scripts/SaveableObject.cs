using UnityEngine;

public interface ISaveableState
{
    string CaptureState();         
    void RestoreState(string json);
}

public class SaveableObject : MonoBehaviour
{
    [System.Serializable]
    class State
    {
        public bool active;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;
        public string[] custom;
    }

    public string Id
    {
        get
        {
            string path = "";
            for (Transform t = transform; t != null; t = t.parent)
                path = "/" + t.name + "#" + t.GetSiblingIndex() + path;
            return path;
        }
    }

    public string Capture()
    {
        ISaveableState[] extras = GetComponents<ISaveableState>();
        string[] custom = new string[extras.Length];
        for (int i = 0; i < extras.Length; i++) custom[i] = extras[i].CaptureState();

        return JsonUtility.ToJson(new State
        {
            active = gameObject.activeSelf,
            position = transform.position,
            rotation = transform.rotation,
            scale = transform.localScale,
            custom = custom
        });
    }

    public void Restore(string json)
    {
        State state = JsonUtility.FromJson<State>(json);
        if (state == null) return;

        CharacterController controller = GetComponent<CharacterController>();
        bool controllerWasOn = controller != null && controller.enabled;
        if (controllerWasOn) controller.enabled = false;

        transform.SetPositionAndRotation(state.position, state.rotation);
        transform.localScale = state.scale;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null && !body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        if (controllerWasOn) controller.enabled = true;

        ISaveableState[] extras = GetComponents<ISaveableState>();
        if (state.custom != null)
            for (int i = 0; i < extras.Length && i < state.custom.Length; i++)
                extras[i].RestoreState(state.custom[i]);

        if (gameObject.activeSelf != state.active) gameObject.SetActive(state.active);
    }
}
