#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")" && pwd)"
SDK="${ANDROID_HOME:-/opt/android-sdk}"
BT="$SDK/build-tools/34.0.0"
PLATFORM="$SDK/platforms/android-34/android.jar"
BUILD="$ROOT/build"
OUT_APK="$ROOT/../releases/apex-rush-debug.apk"

rm -rf "$BUILD"
mkdir -p "$BUILD/gen" "$BUILD/obj" "$BUILD/dex" "$BUILD/assets" "$(dirname "$OUT_APK")"

# Bundle latest offline WebGL game into assets/index.html
cp "$ROOT/../web/index.html" "$BUILD/assets/index.html"

# Link manifest & assets with aapt2
"$BT/aapt2" link \
  --manifest "$ROOT/AndroidManifest.xml" \
  -I "$PLATFORM" \
  -A "$BUILD/assets" \
  -o "$BUILD/unaligned.apk" \
  --java "$BUILD/gen" \
  --auto-add-overlay

# Compile Java sources (targeting Java 8 bytecode for universal Android compatibility)
javac -source 1.8 -target 1.8 -cp "$PLATFORM" -d "$BUILD/obj" \
  $(find "$ROOT/src" "$BUILD/gen" -name "*.java")

# Convert class files to classes.dex with d8
"$BT/d8" --lib "$PLATFORM" --min-api 24 --output "$BUILD/dex" \
  $(find "$BUILD/obj" -name "*.class")

# Pack classes.dex into APK
(cd "$BUILD/dex" && zip -uj "$BUILD/unaligned.apk" classes.dex)

# Zipalign
"$BT/zipalign" -f 4 "$BUILD/unaligned.apk" "$BUILD/aligned.apk"

# Generate debug keystore if needed & sign APK (v1 + v2 + v3)
KEYSTORE="$BUILD/debug.keystore"
if [ ! -f "$KEYSTORE" ]; then
  keytool -genkeypair -v \
    -keystore "$KEYSTORE" -storepass android \
    -alias androiddebugkey -keypass android \
    -keyalg RSA -keysize 2048 -validity 10000 \
    -dname "CN=Android Debug,O=ApexRush,C=US"
fi

"$BT/apksigner" sign \
  --ks "$KEYSTORE" --ks-pass pass:android \
  --key-pass pass:android --ks-key-alias androiddebugkey \
  --out "$OUT_APK" "$BUILD/aligned.apk"

"$BT/apksigner" verify --verbose "$OUT_APK" | head -n 8
ls -lh "$OUT_APK"
