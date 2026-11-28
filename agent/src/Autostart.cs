using System;

namespace GpuWatchdog
{
    /// <summary>
    /// The panel's "Start with Windows" switch. It turns the two sign-in tasks made by tools\scripts\autostart.ps1
    /// ("GPU Watchdog" and "GPU Watchdog keep-alive") on or off together, so when it's off nothing starts the watchdog
    /// at sign-in, not even the keep-alive task. The tasks stay in place, so the switch can turn them back on.
    /// </summary>
    static class Autostart
    {
        const string MainTask = "GPU Watchdog", KeepAliveTask = "GPU Watchdog keep-alive";
        static readonly object Gate = new object();
        static bool? cached; static DateTime cachedAt;

        /// <summary>True when the main sign-in task exists and is on; null when it doesn't exist (autostart.ps1 never ran).</summary>
        public static bool? IsOn()
        {
            lock (Gate)
            {
                if ((DateTime.Now - cachedAt).TotalSeconds < 15) return cached;
                try { dynamic t = Folder().GetTask(MainTask); cached = (bool)t.Enabled; }
                catch { cached = null; }
                cachedAt = DateTime.Now;
                return cached;
            }
        }

        /// <summary>Turns both tasks on or off. Returns an error message, or null when it worked.</summary>
        public static string Set(bool on)
        {
            lock (Gate)
            {
                cachedAt = DateTime.MinValue;
                dynamic folder;
                try { folder = Folder(); } catch (Exception e) { return "Couldn't reach Task Scheduler: " + e.Message; }
                try { dynamic t = folder.GetTask(MainTask); t.Enabled = on; }
                catch (Exception e)
                {
                    return on ? "The start-with-Windows task is missing. Run tools\\Start with Windows.cmd once to create it."
                              : "Couldn't turn off the start-with-Windows task: " + e.Message;
                }
                try { dynamic k = folder.GetTask(KeepAliveTask); k.Enabled = on; } catch { }   // the keep-alive task is optional
                Log.Info(on ? "Start with Windows: on. The watchdog starts in the tray when you sign in."
                            : "Start with Windows: off. Nothing starts the watchdog at sign-in (keep-alive task off too).");
                return null;
            }
        }

        static dynamic Folder()
        {
            dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            svc.Connect();
            return svc.GetFolder("\\");
        }
    }
}
