param()

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$assetsDirectory = Join-Path $repositoryRoot "src\fusion_pad_win\Assets"

function New-RoundedRectanglePath {
    param(
        [float] $X,
        [float] $Y,
        [float] $Width,
        [float] $Height,
        [float] $Radius
    )

    $diameter = $Radius * 2
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc($X, $Y, $diameter, $diameter, 180, 90)
    $path.AddArc($X + $Width - $diameter, $Y, $diameter, $diameter, 270, 90)
    $path.AddArc($X + $Width - $diameter, $Y + $Height - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($X, $Y + $Height - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-FusionPadBitmap {
    param(
        [int] $Width,
        [int] $Height,
        [double] $EmblemScale = 0.88,
        [switch] $Monochrome
    )

    $bitmap = [System.Drawing.Bitmap]::new($Width, $Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bitmap.SetResolution(96, 96)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    $iconSize = [Math]::Min($Width, $Height) * $EmblemScale
    $left = ($Width - $iconSize) / 2.0
    $top = ($Height - $iconSize) / 2.0
    $scale = $iconSize / 256.0

    $graphics.TranslateTransform([float] $left, [float] $top)
    $graphics.ScaleTransform([float] $scale, [float] $scale)

    if($Monochrome){
        $white = [System.Drawing.Color]::White
        $outlineWidth = [Math]::Max(14.0, 1.25 / $scale)
        $touchpad = New-RoundedRectanglePath 48 70 160 137 27
        $outlinePen = [System.Drawing.Pen]::new($white, [float] $outlineWidth)
        $outlinePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $graphics.DrawPath($outlinePen, $touchpad)

        $dotRadius = [Math]::Max(16.0, 1.25 / $scale)
        $dotBrush = [System.Drawing.SolidBrush]::new($white)
        $graphics.FillEllipse($dotBrush, [float] (91 - $dotRadius), [float] (137 - $dotRadius), [float] ($dotRadius * 2), [float] ($dotRadius * 2))
        $graphics.FillEllipse($dotBrush, [float] (145 - $dotRadius), [float] (125 - $dotRadius), [float] ($dotRadius * 2), [float] ($dotRadius * 2))

        $dotBrush.Dispose()
        $outlinePen.Dispose()
        $touchpad.Dispose()
        $graphics.Dispose()
        return $bitmap
    }

    $backgroundPath = New-RoundedRectanglePath 12 12 232 232 52
    $backgroundBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.PointF]::new(32, 24),
        [System.Drawing.PointF]::new(224, 232),
        [System.Drawing.ColorTranslator]::FromHtml("#1B4965"),
        [System.Drawing.ColorTranslator]::FromHtml("#0B132B"))
    $graphics.FillPath($backgroundBrush, $backgroundPath)

    $orbitWidth = [Math]::Max(12.0, 1.2 / $scale)
    $orbitPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml("#FF9D45"), [float] $orbitWidth)
    $orbitPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $orbitPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $orbitPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $orbitPath.AddBezier(70, 99, 84, 54, 151, 39, 184, 85)
    $graphics.DrawPath($orbitPen, $orbitPath)

    $arrow = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $arrow.AddPolygon([System.Drawing.PointF[]] @(
        [System.Drawing.PointF]::new(184, 85),
        [System.Drawing.PointF]::new(165, 80),
        [System.Drawing.PointF]::new(180, 66)))
    $arrowBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml("#FF9D45"))
    $graphics.FillPath($arrowBrush, $arrow)

    # The cube is intentionally omitted at the smallest target sizes so the tray
    # icon retains clean, high-contrast geometry.
    if($iconSize -ge 36){
        $cubeWidth = [Math]::Max(5.5, 1.0 / $scale)
        $cubePen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml("#F3FCFF"), [float] $cubeWidth)
        $cubePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $graphics.DrawPolygon($cubePen, [System.Drawing.PointF[]] @(
            [System.Drawing.PointF]::new(109, 55),
            [System.Drawing.PointF]::new(128, 44),
            [System.Drawing.PointF]::new(147, 55),
            [System.Drawing.PointF]::new(128, 66)))
        $graphics.DrawLine($cubePen, 109, 55, 109, 73)
        $graphics.DrawLine($cubePen, 109, 73, 128, 84)
        $graphics.DrawLine($cubePen, 128, 84, 147, 73)
        $graphics.DrawLine($cubePen, 147, 73, 147, 55)
        $graphics.DrawLine($cubePen, 128, 66, 128, 84)
        $cubePen.Dispose()
    }

    $touchpad = New-RoundedRectanglePath 48 91 160 116 26
    $touchpadFill = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(20, 255, 255, 255))
    $graphics.FillPath($touchpadFill, $touchpad)
    $touchpadWidth = [Math]::Max(11.0, 1.25 / $scale)
    $touchpadPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml("#D9F7FF"), [float] $touchpadWidth)
    $touchpadPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $graphics.DrawPath($touchpadPen, $touchpad)

    $contactRadius = [Math]::Max(15.0, 1.2 / $scale)
    $contactBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml("#47E0D1"))
    $graphics.FillEllipse($contactBrush, [float] (91 - $contactRadius), [float] (145 - $contactRadius), [float] ($contactRadius * 2), [float] ($contactRadius * 2))
    $graphics.FillEllipse($contactBrush, [float] (145 - $contactRadius), [float] (133 - $contactRadius), [float] ($contactRadius * 2), [float] ($contactRadius * 2))

    if($iconSize -ge 40){
        $highlightBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(205, 232, 255, 255))
        $graphics.FillEllipse($highlightBrush, 82, 136, 8, 8)
        $graphics.FillEllipse($highlightBrush, 136, 124, 8, 8)
        $highlightBrush.Dispose()
    }

    $contactBrush.Dispose()
    $touchpadPen.Dispose()
    $touchpadFill.Dispose()
    $touchpad.Dispose()
    $arrowBrush.Dispose()
    $arrow.Dispose()
    $orbitPath.Dispose()
    $orbitPen.Dispose()
    $backgroundBrush.Dispose()
    $backgroundPath.Dispose()
    $graphics.Dispose()
    return $bitmap
}

function Save-FusionPadPng {
    param(
        [string] $Name,
        [int] $Width,
        [int] $Height,
        [double] $EmblemScale,
        [switch] $Monochrome
    )

    $bitmap = New-FusionPadBitmap -Width $Width -Height $Height -EmblemScale $EmblemScale -Monochrome:$Monochrome
    $path = Join-Path $assetsDirectory $Name
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

function New-FusionPadPngBytes {
    param([int] $Size)

    $bitmap = New-FusionPadBitmap -Width $Size -Height $Size -EmblemScale 0.94
    $stream = [System.IO.MemoryStream]::new()
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    $bytes = $stream.ToArray()
    $stream.Dispose()
    Write-Output -NoEnumerate $bytes
}

function Save-FusionPadIco {
    param([string] $Path)

    $sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
    $images = [System.Collections.Generic.List[byte[]]]::new()
    foreach($size in $sizes){
        $images.Add([byte[]] (New-FusionPadPngBytes $size))
    }
    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
    $writer = [System.IO.BinaryWriter]::new($stream)

    $writer.Write([uint16] 0)
    $writer.Write([uint16] 1)
    $writer.Write([uint16] $sizes.Count)

    $offset = 6 + (16 * $sizes.Count)
    for($index = 0; $index -lt $sizes.Count; $index++){
        $size = $sizes[$index]
        $writer.Write([byte] $(if($size -eq 256){ 0 } else { $size }))
        $writer.Write([byte] $(if($size -eq 256){ 0 } else { $size }))
        $writer.Write([byte] 0)
        $writer.Write([byte] 0)
        $writer.Write([uint16] 1)
        $writer.Write([uint16] 32)
        $writer.Write([uint32] $images[$index].Length)
        $writer.Write([uint32] $offset)
        $offset += $images[$index].Length
    }

    foreach($image in $images) {
        $writer.Write($image)
    }

    $writer.Dispose()
    $stream.Dispose()
}

Save-FusionPadPng "icon-52.png" 52 52 0.94
Save-FusionPadIco (Join-Path $assetsDirectory "icon.ico")

$targetSizes = @(16, 24, 32, 48, 256)
foreach($size in $targetSizes){
    Save-FusionPadPng "logo-44.targetsize-$size.png" $size $size 0.94
    Save-FusionPadPng "logo-44.targetsize-${size}_altform-lightunplated.png" $size $size 0.94
    Save-FusionPadPng "logo-44.targetsize-${size}_altform-unplated.png" $size $size 0.94
    Save-FusionPadPng "logo-44.altform-lightunplated_targetsize-$size.png" $size $size 0.94
    Save-FusionPadPng "logo-44.altform-unplated_targetsize-$size.png" $size $size 0.94
}

$squareAssets = @{
    "logo-44" = @(44, 55, 66, 88, 176)
    "logo-150" = @(150, 188, 225, 300, 600)
    "logo-512" = @(50, 63, 75, 100, 200)
    "SmallTile" = @(71, 89, 107, 142, 284)
    "LargeTile" = @(310, 388, 465, 620, 1240)
}
$scales = @(100, 125, 150, 200, 400)
foreach($assetName in $squareAssets.Keys){
    for($index = 0; $index -lt $scales.Count; $index++){
        $size = $squareAssets[$assetName][$index]
        $emblemScale = if($assetName -like "*Tile"){ 0.62 } else { 0.72 }
        Save-FusionPadPng "$assetName.scale-$($scales[$index]).png" $size $size $emblemScale
    }
}

$wideSizes = @(@(310,150), @(388,188), @(465,225), @(620,300), @(1240,600))
$splashSizes = @(@(620,300), @(775,375), @(930,450), @(1240,600), @(2480,1200))
for($index = 0; $index -lt $scales.Count; $index++){
    Save-FusionPadPng "WideTile.scale-$($scales[$index]).png" $wideSizes[$index][0] $wideSizes[$index][1] 0.62
    Save-FusionPadPng "SplashScreen.scale-$($scales[$index]).png" $splashSizes[$index][0] $splashSizes[$index][1] 0.54
}

$badgeSizes = @(24, 30, 36, 48, 96)
for($index = 0; $index -lt $scales.Count; $index++){
    Save-FusionPadPng "BadgeLogo.scale-$($scales[$index]).png" $badgeSizes[$index] $badgeSizes[$index] 0.78 -Monochrome
}

Write-Output "fusion_pad_win icon assets regenerated in $assetsDirectory"
