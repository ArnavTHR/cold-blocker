using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class ChallengeWindow : Window
    {
        private readonly string expectedText;

        public ChallengeWindow(string challenge)
        {
            expectedText = challenge;

            InitializeComponent();

            TypingInput.MaxLength = expectedText.Length;

            DataObject.AddPastingHandler(
                TypingInput,
                PreventPaste
            );

            Loaded += (_, _) =>
            {
                TypingInput.Focus();
                UpdateProgress();
            };
        }

        // Prevent clipboard pasting

        private void PreventPaste(
            object sender,
            DataObjectPastingEventArgs e)
        {
            e.CancelCommand();
        }

        // Prevent paste keyboard shortcuts

        private void TypingInput_PreviewKeyDown(
            object sender,
            KeyEventArgs e)
        {
            bool controlPressed =
                Keyboard.Modifiers.HasFlag(
                    ModifierKeys.Control
                );

            bool shiftPressed =
                Keyboard.Modifiers.HasFlag(
                    ModifierKeys.Shift
                );

            if ((controlPressed && e.Key == Key.V) ||
                (shiftPressed && e.Key == Key.Insert))
            {
                e.Handled = true;
            }
        }

        // Reject multi-character text insertion

        private void TypingInput_PreviewTextInput(
            object sender,
            TextCompositionEventArgs e)
        {
            if (e.Text.Length != 1)
            {
                e.Handled = true;
            }
        }

        // Update progress whenever typing changes

        private void TypingInput_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            UpdateProgress();
        }

        // Calculate typing accuracy and progress

        private void UpdateProgress()
        {
            string typed = TypingInput.Text;

            int correct =
                ChallengeService.CountCorrectCharacters(
                    expectedText,
                    typed
                );

            double percentage =
                (double)correct / expectedText.Length * 100;

            ChallengeProgress.Value = percentage;

            bool hasError = correct < typed.Length;

            ProgressText.Text =
                $"{correct} / {expectedText.Length}" +
                $" characters   |   {percentage:F1}%";

            TypingInput.Foreground = (Brush)FindResource(
                hasError
                    ? "DangerBrush"
                    : "PrimaryTextBrush"
            );

            if (hasError)
            {
                ProgressText.Text +=
                    $"   |   Error at character {correct + 1}";
            }

            ReferenceText.Inlines.Clear();

            // Correctly typed portion

            var completed = new Run(
                expectedText[..correct]
            );

            completed.Foreground =
                (Brush)FindResource("SuccessBrush");

            ReferenceText.Inlines.Add(completed);

            // Current character and remaining text

            if (correct < expectedText.Length)
            {
                var current = new Run(
                    expectedText[correct].ToString()
                );

                current.Background =
                    (Brush)FindResource(
                        hasError
                            ? "DangerBrush"
                            : "AccentBrush"
                    );

                current.Foreground = Brushes.Black;

                ReferenceText.Inlines.Add(current);

                var remaining = new Run(
                    expectedText[(correct + 1)..]
                );

                ReferenceText.Inlines.Add(remaining);

                Dispatcher.BeginInvoke(
                    DispatcherPriority.Loaded,
                    new Action(() =>
                    {
                        if (current.Parent != null)
                        {
                            current.BringIntoView();
                        }
                    })
                );
            }

            // Enable unlocking only after an exact match

            UnlockButton.IsEnabled =
                ChallengeService.IsComplete(
                    expectedText,
                    typed
                );
        }

        // Successful challenge completion

        private void Unlock_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (ChallengeService.IsComplete(
                expectedText,
                TypingInput.Text))
            {
                DialogResult = true;
            }
        }

        // Return to the active focus session

        private void Cancel_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}