namespace Meitou.Ios.Display;

/// <summary>
/// The planets of Meitou's icon at the right edge of the start screen, behind the panels, until something starts. The dark round them is the test
/// screen's.
/// </summary>
internal sealed class StartPicture : UIView
{
    /// <summary>
    /// The picture's file in the app, square and clear round the planets.
    /// </summary>
    private const string FileName = "StartPicture.png";

    /// <summary>
    /// The picture's side, and how far its centre is left of the right edge and below the middle, as parts of the screen's height: the large planet is
    /// whole, the small one is cut off.
    /// </summary>
    private const float Side = 1.234f, FromRight = 0.313f, BelowMiddle = 0.081f;

    /// <summary>
    /// Shows the picture. Not through UIKit's cache, which would keep its memory from the game.
    /// </summary>
    private readonly UIImageView _picture = new(UIImage.FromFile(Path.Combine(AppContext.BaseDirectory, FileName)));

    /// <summary>
    /// Builds the view.
    /// </summary>
    public StartPicture()
    {
        UserInteractionEnabled = false;
        AddSubview(_picture);
    }

    /// <summary>
    /// Fills <paramref name="view"/> with this view; what is added later goes over it.
    /// </summary>
    public void Place(UIView view)
    {
        Frame = view.Bounds;
        AutoresizingMask = UIViewAutoresizing.FlexibleDimensions;
        view.AddSubview(this);
    }

    /// <inheritdoc/>
    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        nfloat height = Bounds.Height, side = height * Side;
        CGPoint centre = new(Bounds.Width - (height * FromRight), (height / 2) + (height * BelowMiddle));
        _picture.Frame = new CGRect(centre.X - (side / 2), centre.Y - (side / 2), side, side);
    }

    /// <summary>
    /// Takes the picture off the screen for good and gives its memory back.
    /// </summary>
    public void Drop()
    {
        RemoveFromSuperview();
        UIImage? image = _picture.Image;
        _picture.Image = null;
        image?.Dispose();
    }
}
