using UnityEngine;

[CreateAssetMenu(menuName = "AVG/Dialogue Voice Table")]
public sealed class DialogueVoiceTable : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        [Tooltip("DialogSystem 中的 animation_number，如 101。")]
        public int dialogue;
        [Min(0), Tooltip("正文从第 1 句起，含旁白，不计角色标签。第 0 句用于进入该分支的选项。")]
        public int line;
        public AudioClip clip;
    }

    [Tooltip("每批录音可单独建表，只填写有配音的句子。")]
    public Entry[] entries = System.Array.Empty<Entry>();
}
