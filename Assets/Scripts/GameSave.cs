using System;
using System.IO;
using UnityEngine;

namespace SkyIslands
{
    public static class GameSave
    {
        public static string PathName=>Path.Combine(Application.persistentDataPath,"ether-catan-v4.json");
        public static void Write(GameModel model)
        {
            var issue=model.Validate();if(issue!=null)throw new InvalidDataException(issue);
            string temp=PathName+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(model,true));
            if(File.Exists(PathName))File.Replace(temp,PathName,PathName+".backup");else File.Move(temp,PathName);
        }
        public static GameModel Read()
        {
            var game=JsonUtility.FromJson<GameModel>(File.ReadAllText(PathName));
            if(game==null)throw new InvalidDataException("Empty save");var issue=game.Validate();if(issue!=null)throw new InvalidDataException(issue);return game;
        }
    }
}
