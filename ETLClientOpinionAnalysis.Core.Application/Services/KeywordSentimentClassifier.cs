using ETLClientOpinionAnalysis.Core.Application.Interfaces;

namespace ETLClientOpinionAnalysis.Core.Application.Services
{
    public class KeywordSentimentClassifier : ISentimentClassifier
    {
        private const int Positive = 1;
        private const int Neutral = 2;
        private const int Negative = 3;

        private static readonly string[] NegativePhrases =
        {
            "mala calidad", "pésima", "dañado", "no volvería a comprar", "no cumple", "no cumplió",
            "no funciona", "decepcionado", "insatisfecho", "dejó de funcionar", "no lo recomiendo",
            "no resolvió", "lento", "se rompió", "no era lo que esperaba", "tardío", "malo"
        };

        private static readonly string[] PositivePhrases =
        {
            "excelente", "me encanta", "recomendable", "satisfecho", "superó", "perfecto", "superior",
            "contento", "gran relación", "volvería a comprar", "eficiente", "recomiendo"
        };

        public int Classify(string comment)
        {
            var text = Normalize(comment);

            var negatives = 0;
            foreach (var phrase in NegativePhrases)
            {
                negatives += CountAndRemove(ref text, phrase);
            }

            var positives = 0;
            foreach (var phrase in PositivePhrases)
            {
                positives += CountAndRemove(ref text, phrase);
            }

            if (positives > negatives) return Positive;
            if (negatives > positives) return Negative;
            return Neutral;
        }

        #region Private Methods
        private static string Normalize(string text)
        {
            var letters = text.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray();
            var words = new string(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return " " + string.Join(' ', words) + " ";
        }

        private static int CountAndRemove(ref string text, string phrase)
        {
            var key = $" {phrase} ";
            var count = (text.Length - text.Replace(key, "").Length) / key.Length;
            text = text.Replace(key, " ");
            return count;
        }
        #endregion
    }
}
