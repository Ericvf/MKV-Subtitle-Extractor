using System;

namespace Fex.Matroska
{
    public class TimeCode
    {
        private TimeSpan time;

        public TimeCode(TimeSpan timeSpan)
        {
            this.TimeSpan = timeSpan;
        }

        public TimeCode(int hour, int minute, int seconds, int milliseconds)
        {
            this.time = new TimeSpan(0, hour, minute, seconds, milliseconds);
        }

        public void AddTime(double milliseconds)
        {
            this.time = TimeSpan.FromMilliseconds(this.time.TotalMilliseconds + milliseconds);
        }

        public void AddTime(long milliseconds)
        {
            this.time = TimeSpan.FromMilliseconds(this.time.TotalMilliseconds + milliseconds);
        }

        public void AddTime(TimeSpan timeSpan)
        {
            this.time = TimeSpan.FromMilliseconds(this.time.TotalMilliseconds + timeSpan.TotalMilliseconds);
        }

        public void AddTime(int hour, int minutes, int seconds, int milliseconds)
        {
            this.Hours += hour;
            this.Minutes += minutes;
            this.Seconds += seconds;
            this.Milliseconds += milliseconds;
        }

        public override string ToString()
        {
            return string.Format("{0:00}:{1:00}:{2:00},{3:000}", new object[] { this.time.Hours, this.time.Minutes, this.time.Seconds, this.time.Milliseconds });
        }

        public int Hours
        {
            get
            {
                return this.time.Hours;
            }
            set
            {
                this.time = new TimeSpan(0, value, this.time.Minutes, this.time.Seconds, this.time.Milliseconds);
            }
        }

        public int Milliseconds
        {
            get
            {
                return this.time.Milliseconds;
            }
            set
            {
                this.time = new TimeSpan(0, this.time.Hours, this.time.Minutes, this.time.Seconds, value);
            }
        }

        public int Minutes
        {
            get
            {
                return this.time.Minutes;
            }
            set
            {
                this.time = new TimeSpan(0, this.time.Hours, value, this.time.Seconds, this.time.Milliseconds);
            }
        }

        public int Seconds
        {
            get
            {
                return this.time.Seconds;
            }
            set
            {
                this.time = new TimeSpan(0, this.time.Hours, this.time.Minutes, value, this.time.Milliseconds);
            }
        }

        public TimeSpan TimeSpan
        {
            get
            {
                return this.time;
            }
            set
            {
                this.time = value;
            }
        }

        public double TotalMilliseconds
        {
            get
            {
                return this.time.TotalMilliseconds;
            }
            set
            {
                this.time = TimeSpan.FromMilliseconds(value);
            }
        }
    }
}
