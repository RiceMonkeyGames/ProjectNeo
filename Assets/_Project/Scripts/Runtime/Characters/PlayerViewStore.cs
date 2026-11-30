using System;
using System.IO;
using UnityEngine;

namespace ProjectNeo.Characters
{
    /// <summary>
    /// 고른 시점을 폴더 안의 view.json 하나에 저장하고 읽는다(COMBAT-26). 저장 슬롯과 상관없이 PC마다 하나다.
    /// 파일이 없거나 깨졌으면 3인칭을 쓰고 게임을 멈추지 않는다.
    /// </summary>
    public sealed class PlayerViewStore
    {
        public const string FileName = "view.json";
        readonly string directory;

        public string FilePath => Path.Combine(directory, FileName);
        /// <summary>마지막 저장·읽기의 오류. 없으면 빈 문자열.</summary>
        public string LastError { get; private set; } = string.Empty;

        public PlayerViewStore(string folder)
        {
            if (string.IsNullOrEmpty(folder)) throw new ArgumentException("Settings directory is required.", nameof(folder));
            directory = folder;
        }

        public PlayerViewMode Load()
        {
            LastError = string.Empty;
            try
            {
                if (!File.Exists(FilePath)) return PlayerViewMode.ThirdPerson;
                PlayerViewData data = JsonUtility.FromJson<PlayerViewData>(File.ReadAllText(FilePath));
                if (data != null && Enum.IsDefined(typeof(PlayerViewMode), data.mode)) return data.mode;
                LastError = "Unreadable view settings file.";
            }
            catch (Exception exception) when (IsFileError(exception) || exception is ArgumentException)
            {
                LastError = exception.Message;
            }
            return PlayerViewMode.ThirdPerson;
        }

        /// <summary>임시 파일에 다 쓴 뒤 바꿔치기한다. 실패하면 false.</summary>
        public bool Save(PlayerViewMode mode)
        {
            LastError = string.Empty;
            string temp = FilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(temp, JsonUtility.ToJson(new PlayerViewData { mode = mode }, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
                return true;
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                LastError = exception.Message;
                return false;
            }
        }

        static bool IsFileError(Exception exception) =>
            exception is IOException || exception is UnauthorizedAccessException || exception is NotSupportedException;
    }
}
