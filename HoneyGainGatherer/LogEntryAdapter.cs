using System.Collections.Generic;

using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Widget;

using AndroidX.Core.Content;

namespace HoneyGainGatherer
{
    /// <summary>
    /// Renders the simplified activity log of the main screen with alternating row backgrounds.
    /// </summary>
    internal sealed class LogEntryAdapter : ArrayAdapter<string>
    {
        private readonly Context context;

        /// <summary>
        /// Initialises a new instance of the <see cref="LogEntryAdapter"/> class.
        /// </summary>
        /// <param name="context">The context that provides the row resources.</param>
        /// <param name="summaries">The simplified activity entries.</param>
        internal LogEntryAdapter(Context context, IList<string> summaries)
            : base(context, Resource.Layout.log_row, summaries)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public override View GetView(int position, View? convertView, ViewGroup parent)
        {
            View row = base.GetView(position, convertView, parent);

            int colourResource = Resource.Color.log_row_even;

            if (position % 2 != 0)
            {
                colourResource = Resource.Color.log_row_odd;
            }

            row.SetBackgroundColor(new Color(ContextCompat.GetColor(context, colourResource)));

            return row;
        }
    }
}
