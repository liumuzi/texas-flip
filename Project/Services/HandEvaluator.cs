using TexasFlip.Models;

namespace TexasFlip.Services;

public class HandEvaluator
{
    public enum HandRank
    {
        HighCard,
        OnePair,
        TwoPair,
        ThreeOfAKind,
        Straight,
        Flush,
        FullHouse,
        FourOfAKind,
        StraightFlush,
        RoyalFlush
    }

    public class HandValue : IComparable<HandValue>
    {
        public HandRank Rank { get; set; }
        public List<int> Kickers { get; set; } = new();

        public int CompareTo(HandValue? other)
        {
            if (other == null) return 1;
            
            if (Rank != other.Rank)
                return Rank.CompareTo(other.Rank);

            for (int i = 0; i < Math.Min(Kickers.Count, other.Kickers.Count); i++)
            {
                if (Kickers[i] != other.Kickers[i])
                    return Kickers[i].CompareTo(other.Kickers[i]);
            }

            return 0;
        }
    }

    public static HandValue EvaluateHand(List<Card> holeCards, List<Card> communityCards)
    {
        var allCards = holeCards.Concat(communityCards).ToList();
        
        // Generate all 5-card combinations
        var bestHand = new HandValue { Rank = HandRank.HighCard, Kickers = new List<int>() };
        
        foreach (var combo in GetCombinations(allCards, 5))
        {
            var handValue = Evaluate5Cards(combo);
            if (handValue.CompareTo(bestHand) > 0)
                bestHand = handValue;
        }

        return bestHand;
    }

    private static HandValue Evaluate5Cards(List<Card> cards)
    {
        var sortedCards = cards.OrderByDescending(c => c.Rank).ToList();
        var ranks = sortedCards.Select(c => (int)c.Rank).ToList();
        var suits = sortedCards.Select(c => c.Suit).ToList();

        bool isFlush = suits.Distinct().Count() == 1;
        bool isStraight = IsStraight(ranks);

        var rankGroups = ranks.GroupBy(r => r).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).ToList();

        if (isStraight && isFlush)
        {
            if (ranks[0] == 14) // Ace high
                return new HandValue { Rank = HandRank.RoyalFlush, Kickers = ranks };
            return new HandValue { Rank = HandRank.StraightFlush, Kickers = ranks };
        }

        if (rankGroups[0].Count() == 4)
            return new HandValue { Rank = HandRank.FourOfAKind, Kickers = new List<int> { rankGroups[0].Key, rankGroups[1].Key } };

        if (rankGroups[0].Count() == 3 && rankGroups[1].Count() == 2)
            return new HandValue { Rank = HandRank.FullHouse, Kickers = new List<int> { rankGroups[0].Key, rankGroups[1].Key } };

        if (isFlush)
            return new HandValue { Rank = HandRank.Flush, Kickers = ranks };

        if (isStraight)
            return new HandValue { Rank = HandRank.Straight, Kickers = ranks };

        if (rankGroups[0].Count() == 3)
            return new HandValue { Rank = HandRank.ThreeOfAKind, Kickers = new List<int> { rankGroups[0].Key, rankGroups[1].Key, rankGroups[2].Key } };

        if (rankGroups[0].Count() == 2 && rankGroups[1].Count() == 2)
            return new HandValue { Rank = HandRank.TwoPair, Kickers = new List<int> { rankGroups[0].Key, rankGroups[1].Key, rankGroups[2].Key } };

        if (rankGroups[0].Count() == 2)
            return new HandValue { Rank = HandRank.OnePair, Kickers = new List<int> { rankGroups[0].Key, rankGroups[1].Key, rankGroups[2].Key, rankGroups[3].Key } };

        return new HandValue { Rank = HandRank.HighCard, Kickers = ranks };
    }

    private static bool IsStraight(List<int> ranks)
    {
        // Check normal straight
        for (int i = 0; i < ranks.Count - 1; i++)
        {
            if (ranks[i] - ranks[i + 1] != 1)
            {
                // Check for A-2-3-4-5 (wheel)
                if (i == 0 && ranks[0] == 14 && ranks[1] == 5 && ranks[2] == 4 && ranks[3] == 3 && ranks[4] == 2)
                    return true;
                return false;
            }
        }
        return true;
    }

    private static IEnumerable<List<T>> GetCombinations<T>(List<T> list, int length)
    {
        if (length == 1) return list.Select(t => new List<T> { t });
        
        return GetCombinations(list, length - 1)
            .SelectMany(t => list.Where(e => list.IndexOf(e) > list.IndexOf(t.Last())),
                (t1, t2) => t1.Concat(new List<T> { t2 }).ToList());
    }
}
