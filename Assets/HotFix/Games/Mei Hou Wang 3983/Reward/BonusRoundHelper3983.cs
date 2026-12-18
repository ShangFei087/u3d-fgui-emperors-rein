using System.Collections.Generic;

namespace MeiHouWang_3983
{
    /// <summary>按 BonusData 的千百位排出每一转落在哪些格子。缺的轮次是空转。</summary>
    public static class BonusRoundHelper3983
    {
        public const int InitBonusTime = 3;
        public const int ReelCount = 15;

        public static List<List<int>> Build(IList<int> bonusData)
        {
            var result = new List<List<int>>();
            int maxRound = 0;
            bool hasRoundZero = false;
            for (int i = 0; i < ReelCount; i++)
            {
                int encoded = bonusData != null && i < bonusData.Count ? bonusData[i] : 0;
                if (encoded <= 0)
                    continue;
                int round = ContentModel.GetBonusRound(encoded);
                if (round == 0)
                    hasRoundZero = true;
                if (round > maxRound)
                    maxRound = round;
            }

            int startRound = hasRoundZero ? 0 : 1;
            for (int round = startRound; round <= maxRound; round++)
            {
                var spin = new List<int>();
                for (int i = 0; i < ReelCount; i++)
                {
                    int encoded = bonusData != null && i < bonusData.Count ? bonusData[i] : 0;
                    if (encoded > 0 && ContentModel.GetBonusRound(encoded) == round)
                        spin.Add(i);
                }

                result.Add(spin);
            }

            return result;
        }
    }
}
