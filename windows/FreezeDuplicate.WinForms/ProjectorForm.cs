using System;
using System.Drawing;
using System.Windows.Forms;

namespace FreezeDuplicate.WinForms;

internal sealed class ProjectorForm : Form
{
    private readonly PictureBox pictureBox;

    public ProjectorForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        TopMost = true;

        pictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Black,
            SizeMode = PictureBoxSizeMode.Zoom
        };

        Controls.Add(pictureBox);
    }

    public void ShowOnScreen(Screen target)
    {
        MoveToScreen(target);
        Show();
    }

    public void MoveToScreen(Screen target)
    {
        Bounds = target.Bounds;
    }

    public void SetImage(Bitmap bitmap)
    {
        if (IsDisposed) return;

        var old = pictureBox.Image;
        pictureBox.Image = bitmap;
        old?.Dispose();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        pictureBox.Image?.Dispose();
    }
}

