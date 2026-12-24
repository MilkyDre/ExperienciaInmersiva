param([string]$Folder = 'Logs/CentroTour4K')
Add-Type -AssemblyName System.Drawing
$order = @(1,8,7,6,5,4,2,3,15,11,10,12)
$bitmap = [System.Drawing.Bitmap]::new(1440,1160)
$canvas = [System.Drawing.Graphics]::FromImage($bitmap)
$canvas.Clear([System.Drawing.Color]::FromArgb(24,28,33))
$font = [System.Drawing.Font]::new('Arial',14)
try {
    for ($i=0; $i -lt $order.Count; $i++) {
        $path = Join-Path $Folder ('sala-'+$order[$i]+'.png')
        if (!(Test-Path -LiteralPath $path)) { continue }
        $source = [System.Drawing.Image]::FromFile((Resolve-Path -LiteralPath $path).Path)
        try {
            $x = ($i % 3)*480
            $y = [int][Math]::Floor($i/3)*290
            $canvas.DrawImage($source,$x,$y,480,270)
            $canvas.DrawString(('Sala '+$order[$i]),$font,[System.Drawing.Brushes]::White,$x,$y+269)
        } finally { $source.Dispose() }
    }
    $bitmap.Save((Join-Path (Resolve-Path $Folder).Path 'contacto.jpg'),[System.Drawing.Imaging.ImageFormat]::Jpeg)
} finally { $font.Dispose(); $canvas.Dispose(); $bitmap.Dispose() }
