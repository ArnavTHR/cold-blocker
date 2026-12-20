using System;
using System.IO;
using System.Text.RegularExpressions;

namespace ColdBlocker.Services
{
    public static class ChallengeService
    {
        private static readonly string ChallengePath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "ColdBlocker",
                "challenge.txt"
            );

        public static string LoadChallenge()
        {
            if (!File.Exists(ChallengePath))
            {
                throw new FileNotFoundException(
                    "Please create challenge.txt before starting Hard Block."
                );
            }

            string text = File.ReadAllText(ChallengePath);

            text = Regex.Replace(
                text.Trim(),
                @"\s+",
                " "
            );

            if (text.Length < 20)
            {
                throw new InvalidDataException(
                    "Challenge must contain at least 20 characters."
                );
            }

            if (text.Length > 30000)
            {
                throw new InvalidDataException(
                    "Challenge exceeds 30,000 characters."
                );
            }

            return text;
        }

        public static int CountCorrectCharacters(
            string expected,
            string typed)
        {
            int correct = 0;

            int limit = Math.Min(
                expected.Length,
                typed.Length
            );

            for (int i = 0; i < limit; i++)
            {
                if (expected[i] != typed[i])
                {
                    break;
                }

                correct++;
            }

            return correct;
        }

        public static bool IsComplete(
            string expected,
            string typed)
        {
            return expected.Length > 0 &&
                string.Equals(
                    expected,
                    typed,
                    StringComparison.Ordinal
                );
        }
    }
}