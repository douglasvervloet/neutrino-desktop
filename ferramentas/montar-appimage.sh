#!/usr/bin/env bash
# Monta o AppImage a partir da pasta publicada para linux-x64. Roda no Linux ou no WSL.
# Uso: montar-appimage.sh <pasta publicada> <saída .AppImage> <appimagetool>
# O computador que usa precisa do WebKitGTK 4.1 (Ubuntu: sudo apt install libwebkit2gtk-4.1-0)
set -euo pipefail
pasta="$(readlink -f "$1")"; saida="$(readlink -f "$2")"; ferramenta="$(readlink -f "$3")"
raiz="$(dirname "$(dirname "$(readlink -f "$0")")")"
# No disco do Linux: o /mnt/<letra> do WSL não guarda o bit de execução
trabalho="$(mktemp -d)"; trap 'rm -rf "$trabalho"' EXIT
appdir="$trabalho/JuniorN.AppDir"
mkdir -p "$appdir/usr/bin"
cp "$pasta"/{JuniorN,*.so} "$appdir/usr/bin/"
chmod +x "$appdir/usr/bin/JuniorN"
cp "$raiz/junior.png" "$appdir/junior.png"
ln -s junior.png "$appdir/.DirIcon"
ln -s usr/bin/JuniorN "$appdir/AppRun"
cat > "$appdir/junior.desktop" <<'FIM'
[Desktop Entry]
Type=Application
Name=Junior N
Comment=Converse e programe com o Neutrino-2 no próprio computador
Exec=JuniorN
Icon=junior
StartupWMClass=JuniorN
Categories=Utility;
Terminal=false
FIM
ARCH=x86_64 APPIMAGE_EXTRACT_AND_RUN=1 "$ferramenta" --no-appstream "$appdir" "$saida"
chmod +x "$saida"
