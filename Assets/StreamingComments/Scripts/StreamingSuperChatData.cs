using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Streaming Comments/Super Chat Data", fileName = "SuperChatData")]
public class StreamingSuperChatData : ScriptableObject
{
    [Serializable]
    public class Card
    {
        [SerializeField] private string displayName = "新しいスパチャ";
        [HideInInspector, SerializeField] private string id;
        public string sender = "こまつぶ";
        public Sprite icon;
        [Min(0)] public int amount = 50000;
        [TextArea] public string message;

        public string DisplayName => displayName;
        public string Id => id;

        internal void EnsureUniqueId(HashSet<string> used)
        {
            if (!string.IsNullOrEmpty(id) && used.Add(id)) return;
            id = Guid.NewGuid().ToString("N");
            used.Add(id);
        }

        internal static Card FromMessage(string text, int index)
        {
            return new Card { displayName = $"スパチャ {index + 1}", message = text, id = $"legacy-{index}" };
        }
    }

    [SerializeField] private List<Card> cards = new List<Card>();
    // 以前のアセットを読み込んだときに、本文をカードへ引き継ぐ。
    [SerializeField, HideInInspector] private List<string> messages;
    public IReadOnlyList<Card> Cards => cards;

    private void OnEnable() => UpgradeMessages();

    private void OnValidate()
    {
        UpgradeMessages();
        var used = new HashSet<string>();
        foreach (Card card in cards)
            card?.EnsureUniqueId(used);
    }

    private void UpgradeMessages()
    {
        if (messages == null || messages.Count == 0) return;
        for (int i = 0; i < messages.Count; i++)
            cards.Add(Card.FromMessage(messages[i], i));
        messages.Clear();
    }

    public Card FindCard(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return cards.Find(card => card != null && card.Id == id);
    }
}

// イベント側でアセットとカードを1組として指定する。
[Serializable]
public struct StreamingSuperChatSelection
{
    [SerializeField] private StreamingSuperChatData data;
    [SerializeField] private string cardId;

    public StreamingSuperChatData.Card Resolve() => data == null ? null : data.FindCard(cardId);
}
