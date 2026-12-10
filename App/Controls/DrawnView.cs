namespace App.Controls
{
    /// <summary>
    /// Base for the small custom-drawn controls: the view is its own drawable and
    /// redraws whenever one of its bindable properties changes.
    /// Colour properties are plain bindables, so they accept {DynamicResource ...} and follow theme swaps.
    /// </summary>
    public abstract class DrawnView : GraphicsView, IDrawable
    {
        protected DrawnView()
        {
            Drawable = this;
            InputTransparent = true;
        }

        public abstract void Draw(ICanvas canvas, RectF dirtyRect);

        protected static BindableProperty Create<TOwner, TValue>(string name, TValue defaultValue)
            where TOwner : DrawnView =>
            BindableProperty.Create(name, typeof(TValue), typeof(TOwner), defaultValue,
                propertyChanged: (b, _, _) => ((DrawnView)b).Invalidate());
    }
}
