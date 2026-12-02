using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class ObjectState
{
    public string scene;   // which level the object lives in
    public string id;      // SaveableObject.Id
    public string json;    // that object's saved data
}

[System.Serializable]
public class SaveData
{
    public string sceneName;
    public Vector3 playerPosition;
    public int score;
    public float playTime;
    public List<ObjectState> objects = new List<ObjectState>();   // NEW: everything marked SaveableObject
}

public static class SaveSystem
{
    static string Path_ => Path.Combine(Application.persistentDataPath, "save.json");

    public static bool HasSave() => File.Exists(Path_);

    public static void Save(SaveData data)
    {
        File.WriteAllText(Path_, JsonUtility.ToJson(data, true));
        Debug.Log("Saved to " + Path_);
    }

    public static SaveData Load()
    {
        if (!HasSave()) return null;
        SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(Path_));
        if (data != null && data.objects == null) data.objects = new List<ObjectState>();   // older saves
        return data;
    }

    public static void Delete()
    {
        if (HasSave()) File.Delete(Path_);
    }
}
