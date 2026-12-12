using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace Fex.Matroska
{
    public class Subtitle
    {
        private List<Paragraph> paragraphs = new List<Paragraph>();

        public List<Paragraph> Paragraphs
        {
            get
            {
                return this.paragraphs;
            }
        }

        public string ToSrtFormat()
        {
            var srtOutput = new StringBuilder();

            int index = 0;
            foreach (var p in this.paragraphs)
            {
                srtOutput.AppendLine((++index).ToString());
                srtOutput.AppendLine(p.ToString());
                srtOutput.AppendLine();
            }

            return srtOutput.ToString();
        }
    }
}
