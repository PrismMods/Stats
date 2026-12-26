using PrismLib.UI.Toolkit;

/// The page turner's wheel, which PrismLib.UI has no tests of its own for.
internal static partial class Program
{
    private static void Wheel()
    {
        // Frames of 1/120 s from the first; returns the pages turned.
        int Send(ReelWheel wheel, float from, params float[] frames)
        {
            int turned = 0;
            for (int i = 0; i < frames.Length; i++) turned += wheel.Push(frames[i], from + i / 120f);
            return turned;
        }
        float[] Swipe(float first, int frames) { var all = new float[frames]; for (int i = 0; i < frames; i++) all[i] = first * (float)System.Math.Pow(0.96, i); return all; }

        Test("one notch of a wheel turns one page, down the list when pulled down", () =>
        {
            Equal(1, new ReelWheel().Push(-1f, 5f)); Equal(-1, new ReelWheel().Push(1f, 5f)); Equal(0, new ReelWheel().Push(0f, 5f));
        });

        Test("a wheel clicked on in peace turns a page each time", () =>
        {
            var wheel = new ReelWheel(); int turned = 0;
            for (int i = 0; i < 5; i++) turned += wheel.Push(-1f, 1f + i * 0.3f);
            Equal(5, turned);
        });

        Test("a wheel spun fast turns some pages, not all it passes", () =>
        {
            var wheel = new ReelWheel(); int turned = 0;
            for (int i = 0; i < 10; i++) turned += wheel.Push(-1f, 1f + i * 0.09f);
            True(turned >= 3 && turned <= 5, turned.ToString());
        });

        Test("a swipe on a trackpad turns one page, however long it runs on", () =>
        {
            Equal(1, Send(new ReelWheel(), 1f, Swipe(-3f, 200)));
            Equal(1, Send(new ReelWheel(), 1f, Swipe(-12f, 240)));
        });

        Test("a second swipe turns the next page while the first still runs on", () =>
        {
            var wheel = new ReelWheel();
            Equal(1, Send(wheel, 1f, Swipe(-6f, 60)));
            Equal(1, Send(wheel, 1.5f, Swipe(-6f, 60)));
        });

        Test("and one the other way turns back at once", () =>
        {
            var wheel = new ReelWheel();
            Equal(1, Send(wheel, 1f, Swipe(-6f, 40)));
            Equal(-1, Send(wheel, 1f + 40 / 120f, Swipe(2f, 40)));
        });

        Test("a finger resting on the trackpad turns nothing", () => Equal(0, Send(new ReelWheel(), 1f, -0.1f, -0.1f, 0f, -0.1f, 0f, 0f, 0.1f)));

        Test("slow notches of a Mac's wheel, a tenth each, add up", () =>
        {
            var wheel = new ReelWheel();
            Equal(0, wheel.Push(-0.1f, 1f)); Equal(0, wheel.Push(-0.1f, 1.3f)); Equal(1, wheel.Push(-0.1f, 1.6f));
            Equal(0, wheel.Push(-0.1f, 5f));
        });
    }
}
