using System;

using Android.App;
using Android.Views;

using AndroidX.Core.Graphics;
using AndroidX.Core.View;

using JavaObject = Java.Lang.Object;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Keeps the content of a screen clear of the system bars and of the keyboard.
    /// </summary>
    public static class SystemBarPadding
    {
        /// <summary>
        /// Draws the window edge to edge so that the insets of the system bars are reported to the content.
        /// </summary>
        /// <param name="activity">The activity whose window is adjusted.</param>
        public static void EnableEdgeToEdge(Activity activity)
        {
            ArgumentNullException.ThrowIfNull(activity);

            WindowCompat.SetDecorFitsSystemWindows(activity.Window!, false);
        }

        /// <summary>
        /// Pads a view by the system bars and by the keyboard, on top of its own padding.
        /// </summary>
        /// <param name="root">The content root of the screen.</param>
        public static void ApplyTo(View root)
        {
            ArgumentNullException.ThrowIfNull(root);

            int initialLeft = root.PaddingLeft;
            int initialTop = root.PaddingTop;
            int initialRight = root.PaddingRight;
            int initialBottom = root.PaddingBottom;

            ViewCompat.SetOnApplyWindowInsetsListener(
                root,
                new InsetsListener(root, initialLeft, initialTop, initialRight, initialBottom));

            ViewCompat.RequestApplyInsets(root);
        }

        private sealed class InsetsListener(
            View root,
            int initialLeft,
            int initialTop,
            int initialRight,
            int initialBottom) : JavaObject, IOnApplyWindowInsetsListener
        {
            private readonly View root = root;
            private readonly int initialLeft = initialLeft;
            private readonly int initialTop = initialTop;
            private readonly int initialRight = initialRight;
            private readonly int initialBottom = initialBottom;

            /// <summary>
            /// Applies the system bar and keyboard insets to the padded content.
            /// </summary>
            /// <param name="view">The view that received the insets.</param>
            /// <param name="insets">The insets that the platform reported.</param>
            /// <returns>The insets, unchanged.</returns>
            public WindowInsetsCompat OnApplyWindowInsets(View? view, WindowInsetsCompat? insets)
            {
                if (insets is null)
                {
                    return null!;
                }

                Insets systemBars = insets.GetInsets(
                    WindowInsetsCompat.Type.SystemBars() | WindowInsetsCompat.Type.DisplayCutout());
                int keyboardBottom = insets.GetInsets(WindowInsetsCompat.Type.Ime()).Bottom;

                root.SetPadding(
                    initialLeft + systemBars.Left,
                    initialTop + systemBars.Top,
                    initialRight + systemBars.Right,
                    initialBottom + Math.Max(systemBars.Bottom, keyboardBottom));

                return insets;
            }
        }
    }
}