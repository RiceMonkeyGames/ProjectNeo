using System;
using System.IO;
using UnityEngine;

namespace ProjectNeo.Controls
{
    /// <summary>
    /// 바꾼 키를 폴더 안의 controls.json 하나에 저장하고 읽는다(UI-11). 저장 슬롯과 상관없이 PC마다 하나다.
    /// 파일이 없거나 깨졌으면 기본 키를 쓰고 게임을 멈추지 않는다.
    /// </summary>
    public sealed class KeyBindingStore
    {
        public const string FileName = "controls.json";
        readonly string directory;

        public string FilePath => Path.Combine(directory, FileName);
        /// <summary>마지막 저장·읽기의 오류. 없으면 빈 문자열.</summary>
        public string LastError { get; private set; } = string.Empty;

        public KeyBindingStore(string folder)
        {
            if (string.IsNullOrEmpty(folder)) throw new ArgumentException("Settings directory is required.", nameof(folder));
            directory = folder;
        }

        public KeyBindingData Load()
        {
            LastError = string.Empty;
            try
            {
                if (!File.Exists(FilePath)) return new KeyBindingData();
                KeyBindingData data = JsonUtility.FromJson<KeyBindingData>(File.ReadAllText(FilePath));
                if (data != null) return data;
                LastError = "Unreadable key settings file.";
            }
            catch (Exception exception) when (IsFileError(exception) || exception is ArgumentException)
            {
                LastError = exception.Message;
            }
            return new KeyBindingData();
        }

        /// <summary>임시 파일에 다 쓴 뒤 바꿔치기한다. 실패하면 false.</summary>
        public bool Save(KeyBindingData data)
        {
            LastError = string.Empty;
            string temp = FilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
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
