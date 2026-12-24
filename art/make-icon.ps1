# Draws the toolbar icon and a large logo for the mod page from the same description.
# Coordinates are on the 38 px grid. White on transparent, like other toolbar icons.
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot
$DefaultFont = "Calibri"
$DefaultTail = "Flame"

function New-Art([int]$size, [string]$path, $background, [string]$Font = $DefaultFont, [string]$Tail = $DefaultTail) {
    $k = $size / 38.0
    # Supersample, then scale down for clean edges.
    $super = 8
    $big = New-Object Drawing.Bitmap ($size * $super), ($size * $super)
    $g = [Drawing.Graphics]::FromImage($big)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform($k * $super, $k * $super)

    $white = New-Object Drawing.SolidBrush ([Drawing.Color]::White)
    $shade = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255, 185, 190, 196))
    function P($x, $y) { New-Object Drawing.PointF ([single]$x), ([single]$y) }
    # A point t along the flight axis from the tail, s to one side of it.
    function A($t, $s) { P (10 + 0.707 * $t + 0.707 * $s) (26 - 0.707 * $t + 0.707 * $s) }
    function Poly($brush, $points) { $g.FillPolygon($brush, [Drawing.PointF[]]$points) }

    # Fins, the near (tail) end larger than the far end for perspective.
    Poly $shade @((A 7 -4.8), (A -1 -10), (A -2.5 -6))
    Poly $shade @((A 7 4.8), (A -1 10), (A -2.5 6))
    # Body, in two tones so it reads as round. It narrows towards the nose.
    Poly $white @((A 0 -6), (A 14 -4.8), (A 14 0), (A 0 0))
    Poly $shade @((A 0 0), (A 14 0), (A 14 4.8), (A 0 6))

    $trail = New-Object Drawing.Pen ([Drawing.Color]::White), 1.4
    $trail.StartCap = 'Round'; $trail.EndCap = 'Round'
    switch ($Tail) {
        'Bell' {
            # Engine bell seen from behind: a ring around the dark throat.
            $state = $g.Save()
            $centre = A -0.5 0
            $g.TranslateTransform($centre.X, $centre.Y)
            $g.RotateTransform(45)
            $g.CompositingMode = 'SourceCopy'
            $clear = New-Object Drawing.SolidBrush ([Drawing.Color]::Transparent)
            $g.FillEllipse($clear, -6.6, -3.4, 13.2, 6.8)
            $g.CompositingMode = 'SourceOver'
            $g.DrawEllipse((New-Object Drawing.Pen ([Drawing.Color]::White), 1.4), -5.6, -2.7, 11.2, 5.4)
            $g.FillEllipse($white, -2.2, -1.1, 4.4, 2.2)
            $g.Restore($state)
        
            # Exhaust streaks.
            $g.DrawLine($trail, (A -5 0), (A -11 0))
            $g.DrawLine($trail, (A -4 -3.6), (A -8 -3.6))
            $g.DrawLine($trail, (A -4 3.6), (A -8 3.6))
        }
        'Flame' {
            # A single plume with a shaded core.
            Poly $white @((A -1.4 -4.6), (A -5 -4.8), (A -13 0), (A -5 4.8), (A -1.4 4.6))
            Poly $shade @((A -1.4 -2.2), (A -4 -2.4), (A -8 0), (A -4 2.4), (A -1.4 2.2))
        }
        'Nozzle' {
            # A flared nozzle in side view and three tongues of flame.
            Poly $shade @((A -0.8 -2.8), (A -3.8 -4.4), (A -3.8 4.4), (A -0.8 2.8))
            Poly $white @((A -5 -3.8), (A -10 -3.4), (A -5 -1.4))
            Poly $white @((A -5 -1.8), (A -13 0), (A -5 1.8))
            Poly $white @((A -5 1.4), (A -10 3.4), (A -5 3.8))
        }
        'Streaks' {
            # No engine at all: just speed lines off a flat tail.
            $g.DrawLine($trail, (A -2.5 0), (A -12.5 0))
            $g.DrawLine($trail, (A -2.5 -4), (A -9 -4))
            $g.DrawLine($trail, (A -2.5 4), (A -9 4))
        }
        'Smoke' {
            # A launch-pad style trail of puffs, shrinking with distance.
            foreach ($puff in @((@(-3, -2.2, 3.1)), (@(-3.4, 2.4, 2.9)), (@(-7, 0.2, 2.7)), (@(-10.5, -0.8, 1.8)), (@(-12.8, 0.8, 1.1)))) {
                $at = A $puff[0] $puff[1]
                $g.FillEllipse($white, [single]($at.X - $puff[2]), [single]($at.Y - $puff[2]), [single](2 * $puff[2]), [single](2 * $puff[2]))
            }
        }
    }

    # The payload: a dashed cylinder and nose cone, for "whatever you put here".
    $dash = New-Object Drawing.Pen ([Drawing.Color]::White), 1.25
    $dash.StartCap = "Flat"; $dash.EndCap = "Flat"
    # Each edge starts and ends on a dash, so the corners stay sharp.
    function Dashed($from, $to, [int]$count) {
        $parts = 2 * $count - 1
        for ($i = 0; $i -lt $parts; $i += 2) {
            $a = $i / $parts; $b = ($i + 1) / $parts
            $g.DrawLine($dash,
                (P ($from.X + ($to.X - $from.X) * $a) ($from.Y + ($to.Y - $from.Y) * $a)),
                (P ($from.X + ($to.X - $from.X) * $b) ($from.Y + ($to.Y - $from.Y) * $b)))
        }
    }
    Dashed (A 16 -4.8) (A 16 4.8) 3
    Dashed (A 16 -4.8) (A 23.5 -4.8) 3
    Dashed (A 16 4.8) (A 23.5 4.8) 3
    Dashed (A 23.5 -4.8) (A 31.5 0) 3
    Dashed (A 23.5 4.8) (A 31.5 0) 3

    # "RLP", fitted into the bottom right corner.
    $letters = New-Object Drawing.Drawing2D.GraphicsPath
    $family = New-Object Drawing.FontFamily $Font
    $letters.AddString("RLP", $family, [int][Drawing.FontStyle]::Bold, 20, (P 0 0), [Drawing.StringFormat]::GenericTypographic)
    $box = $letters.GetBounds()
    $fit = [Math]::Min(18 / $box.Width, 10 / $box.Height)
    $place = New-Object Drawing.Drawing2D.Matrix
    $place.Translate((37.5 - $box.Width * $fit), (37.5 - $box.Height * $fit))
    $place.Scale($fit, $fit)
    $place.Translate(-$box.X, -$box.Y)
    $letters.Transform($place)
    $g.SmoothingMode = "AntiAlias"
    $g.FillPath($white, $letters)
    $g.Dispose()

    $out = New-Object Drawing.Bitmap $size, $size
    $o = [Drawing.Graphics]::FromImage($out)
    if ($background) { $o.Clear($background) }
    $o.InterpolationMode = 'HighQualityBicubic'
    $o.PixelOffsetMode = 'HighQuality'
    $o.DrawImage($big, 0, 0, $size, $size)
    $o.Dispose(); $big.Dispose()
    $out.Save($path, [Drawing.Imaging.ImageFormat]::Png)
    $out.Dispose()
}

$textures = Join-Path $root 'GameData\ReusableLaunchPlatform\Textures'
New-Item -ItemType Directory -Force $textures | Out-Null
# Twice the button's size, so it stays sharp when the UI is scaled up.
New-Art 76 (Join-Path $textures 'toolbar.png') $null
# The mod page has a light or dark background, so the large logo brings its own.
New-Art 512 (Join-Path $PSScriptRoot 'logo.png') ([Drawing.Color]::FromArgb(255, 45, 50, 58))
