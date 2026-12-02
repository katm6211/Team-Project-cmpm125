using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public Transform player;
    float playTime;

    void Start()
    {
        // Auto-load if a save exists
        if (SaveSystem.HasSave()) LoadGame();
    }

    void Update()
    {
        playTime += Time.deltaTime;
    }

    public void SaveGame()
    {
        string scene = SceneManager.GetActiveScene().name;
        SaveData old = SaveSystem.Load();

        SaveData data = new SaveData
        {
            sceneName = scene,
            playerPosition = player != null ? player.position : Vector3.zero,
            score = old != null ? old.score : 0,
            playTime = playTime
        };

        if (old != null)
            foreach (ObjectState saved in old.objects)
                if (saved.scene != scene) data.objects.Add(saved);

        var ids = new HashSet<string>();
        foreach (SaveableObject obj in FindSaveables())
        {
            if (!ids.Add(obj.Id))
                Debug.LogWarning("SaveManager: two SaveableObjects share the id " + obj.Id +
                                 ". Rename one so they differ.", obj);
            data.objects.Add(new ObjectState { scene = scene, id = obj.Id, json = obj.Capture() });
        }

        SaveSystem.Save(data);
    }

    public void LoadGame()
    {
        SaveData data = SaveSystem.Load();
        if (data == null) return;

        playTime = data.playTime;
        string scene = SceneManager.GetActiveScene().name;
        //restore objects, then player
        var states = new Dictionary<string, string>();
        foreach (ObjectState saved in data.objects)
            if (saved.scene == scene) states[saved.id] = saved.json;

        foreach (SaveableObject obj in FindSaveables())
            if (states.TryGetValue(obj.Id, out string json)) obj.Restore(json);

        if (data.sceneName != scene || player == null) return;

        var cc = player.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        player.position = data.playerPosition;
        if (cc) cc.enabled = true;
    }

    static SaveableObject[] FindSaveables() =>
        FindObjectsByType<SaveableObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    void OnApplicationQuit()
    {
        SaveGame();
    }
}
