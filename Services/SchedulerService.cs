using System;
using System.Linq;
using System.Diagnostics;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using ColdBlocker.Models;

namespace ColdBlocker.Services
{
    public class SchedulerService
    {
        private readonly DispatcherTimer timer;

        private bool checking;

        public event Action<StudyTask>? SessionDue;

        public Func<bool>? CanStartSession;

        public SchedulerService()
        {
            timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(10)
            };

            timer.Tick += Timer_Tick;
        }

        public void Start()
        {
            timer.Start();
        }

        public void Stop()
        {
            timer.Stop();
        }

        private void Timer_Tick(
            object? sender,
            EventArgs e)
        {
            CheckSchedules();
        }

        private void CheckSchedules()
        {
            if (checking)
            {
                return;
            }

            checking = true;

            try
            {
                if (CanStartSession?.Invoke() != true)
                {
                    return;
                }

                DateTime now = DateTime.Now;

                var enabledTasks =
                    DatabaseService.GetAutoStartTasks();

                if (enabledTasks.Count == 0)
                {
                    return;
                }

                var tasks =
                    DatabaseService.GetStudyTasks(
                        DateTime.Today,
                        true
                    );

                var dueTask = tasks
                    .Where(task =>
                        enabledTasks.Contains(task.Id) &&
                        !task.IsCompleted &&
                        task.ScheduledAt <= now &&
                        task.ScheduledAt >= now.AddMinutes(-5)
                    )
                    .OrderBy(task => task.ScheduledAt)
                    .FirstOrDefault();

                if (dueTask == null)
                {
                    return;
                }

                DatabaseService.MarkScheduleTriggered(
                    dueTask.Id
                );

                SessionDue?.Invoke(dueTask);
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine(
                    "Scheduler database error: " +
                    ex.Message
                );
            }
            finally
            {
                checking = false;
            }
        }
    }
}