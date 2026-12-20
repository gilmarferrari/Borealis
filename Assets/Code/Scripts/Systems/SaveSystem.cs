using System;
using System.IO;
using UnityEngine;
using System.Runtime.Serialization.Formatters.Binary;

public static class SaveSys
{
    private const string _filename = "player_data.borealis";

    private static string SavePath => Path.Combine(Application.persistentDataPath, _filename);

    public static void SaveData()
    {
        Write(SavePath, new PlayerData());
    }

    public static PlayerData LoadData()
    {
        string savePath = SavePath;

        if (!File.Exists(savePath))
        {
            return CreatePlayerData(savePath);
        }

        try
        {
            PlayerData data;
            var formatter = new BinaryFormatter();

            using (var stream = new FileStream(savePath, FileMode.Open, FileAccess.Read))
            {
                data = formatter.Deserialize(stream) as PlayerData;
            }

            if (data == null)
            {
                return CreatePlayerData(savePath);
            }

            return data;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Failed to load save, creating a new one: {e.Message}");
            return CreatePlayerData(savePath);
        }
    }

    private static PlayerData CreatePlayerData(string savePath)
    {
        var data = new PlayerData();
        Write(savePath, data);
        return data;
    }

    public static PlayerData DeleteData()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
        }

        return null;
    }

    private static void Write(string path, PlayerData data)
    {
        var formatter = new BinaryFormatter();

        using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
        {
            formatter.Serialize(stream, data);
        }
    }
}