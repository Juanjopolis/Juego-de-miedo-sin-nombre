# Vuelve a dibujar los empapelados, alfombras, posters y papeles de la casa.
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path "$aqui\Dibujos.cs" -ReferencedAssemblies System.Drawing
[Dibujos]::Run((Join-Path $aqui '..\Assets\_Juego\Texturas\Propias'))
