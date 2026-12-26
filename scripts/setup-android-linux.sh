#!/usr/bin/env bash
# Adds Android build support to the Linux Unity editor (cloud sessions).
# Usage: scripts/setup-android-linux.sh   (run as root)
# Run scripts/setup-unity-linux.sh first. Then build the dev APK as described
# in docs/build-and-sign.md, "Build in a cloud session".
#
# The script installs these parts in $UNITY_ROOT/Editor/Data/PlaybackEngines/AndroidPlayer:
#   - the Unity Android module
#   - the Android NDK and SDK versions that this Unity version needs
#   - OpenJDK 11 (a link to the apt package)
# It accepts the Android SDK license (https://developer.android.com/studio/terms).
# It is idempotent: it skips the downloads when the parts are present.
#
# If HTTPS_PROXY is set, the script also writes the Gradle settings for the
# proxy to ~/.gradle. Unity does not give JAVA_TOOL_OPTIONS to Gradle. Run the
# script again in each new session, because the proxy port can change.
#
# Network: download.unity3d.com, dl.google.com, and
# maven-central.storage-download.googleapis.com. About 1.5 GB of downloads.
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_ROOT="${UNITY_ROOT:-/opt/unity}"
ANDROID_ROOT="$UNITY_ROOT/Editor/Data/PlaybackEngines/AndroidPlayer"
MARKER="$ANDROID_ROOT/.installed-version"
GRADLE_HOME_DIR="${GRADLE_USER_HOME:-$HOME/.gradle}"
JDK_DIR="/usr/lib/jvm/java-11-openjdk-amd64"

# These versions and SHA-256 values are for this Unity version only. If the
# project moves to a different Unity version, change all of them.
SUPPORTED_UNITY="2022.3.62f3 (96770f904ca7)"
MODULE_URL="https://download.unity3d.com/download_unity/96770f904ca7/MacEditorTargetInstaller/UnitySetup-Android-Support-for-Editor-2022.3.62f3.pkg"
MODULE_SHA256="2ea8d01e7fe58c398e8a66887f441a3b85a24619b6c073e3dc6952a052fddbc4" # DevSkim: ignore DS173237 - not a secret: public checksum
NDK_NAME="android-ndk-r23b"
NDK_URL="https://dl.google.com/android/repository/$NDK_NAME-linux.zip"
NDK_SHA256="c6e97f9c8cfe5b7be0a9e6c15af8e7a179475b7ded23e2d1c1fa0945d6fb4382" # DevSkim: ignore DS173237 - not a secret: public checksum
SDK_TOOLS_VERSION="6.0"
SDK_TOOLS_URL="https://dl.google.com/android/repository/commandlinetools-linux-8092744_latest.zip"
SDK_TOOLS_SHA256="d71f75333d79c9c6ef5c39d3456c6c58c613de30e6a751ea0dbd433e8f8b9cbf" # DevSkim: ignore DS173237 - not a secret: public checksum
SDK_PACKAGES=("platform-tools" "build-tools;34.0.0" "platforms;android-34")

# download URL SHA256 FILE
# Downloads URL to FILE. Returns 1 if the download or the checksum is not correct.
download() {
    echo "Downloading ${1##*/}..."
    curl -fsSL --retry 3 -o "$3" "$1" || return 1
    echo "$2  $3" | sha256sum --check --quiet || return 1
}

# install_module WORK STAGING
# Unpacks the Unity Android module to STAGING. Unity has only a .pkg file for
# it, but the contents also work on Linux.
install_module() {
    download "$MODULE_URL" "$MODULE_SHA256" "$1/module.pkg" || return 1
    mkdir "$1/module" || return 1
    bsdtar -xf "$1/module.pkg" -C "$1/module" || return 1
    bsdtar -xf "$1/module/TargetSupport.pkg.tmp/Payload" -C "$2"
}

# install_ndk WORK STAGING
# Unpacks the Android NDK to STAGING/NDK.
install_ndk() {
    download "$NDK_URL" "$NDK_SHA256" "$1/ndk.zip" || return 1
    unzip -q "$1/ndk.zip" -d "$1/ndk" || return 1
    mv "$1/ndk/$NDK_NAME" "$2/NDK"
}

# install_sdk WORK STAGING
# Installs the Android SDK command-line tools and $SDK_PACKAGES to STAGING/SDK.
install_sdk() {
    local tools="$2/SDK/cmdline-tools/$SDK_TOOLS_VERSION" proxy=() address
    download "$SDK_TOOLS_URL" "$SDK_TOOLS_SHA256" "$1/sdk.zip" || return 1
    unzip -q "$1/sdk.zip" -d "$1/sdk" || return 1
    mkdir -p "$2/SDK/cmdline-tools" || return 1
    mv "$1/sdk/cmdline-tools" "$tools" || return 1

    if [[ -n "${HTTPS_PROXY:-}" ]]; then
        address="$(proxy_address)"
        proxy=(--proxy=http "--proxy_host=${address%:*}" "--proxy_port=${address##*:}")
    fi
    # The answers accept the license. "yes" stops with an error when the pipe
    # closes, so only the result of sdkmanager counts.
    if ! (set +o pipefail; yes 2>/dev/null | JAVA_HOME="$JDK_DIR" "$tools/bin/sdkmanager" \
        --sdk_root="$2/SDK" "${proxy[@]}" "${SDK_PACKAGES[@]}" > "$1/sdk.log" 2>&1); then
        tail -n 15 "$1/sdk.log" >&2
        return 1
    fi
}

# proxy_address
# Prints HOST:PORT from $HTTPS_PROXY, without the scheme and the login.
proxy_address() {
    local address="${HTTPS_PROXY#*://}"
    address="${address%%/*}"
    printf '%s\n' "${address##*@}"
}

# install_android
# Installs all parts in a staging directory, then moves it to $ANDROID_ROOT.
install_android() {
    local work staging part failed=0 pids=()
    work="$(mktemp -d)"
    staging="$ANDROID_ROOT.partial"
    rm -rf "$staging"
    mkdir -p "$staging"

    for part in install_module install_ndk install_sdk; do
        "$part" "$work" "$staging" &
        pids+=("$!")
    done
    for part in "${pids[@]}"; do
        wait "$part" || failed=1
    done
    rm -rf "$work"
    if [[ "$failed" -ne 0 ]]; then
        rm -rf "$staging"
        echo "error: a download or an installation failed. See the messages above." >&2
        return 1
    fi

    ln -s "$JDK_DIR" "$staging/OpenJDK"
    echo "$SUPPORTED_UNITY" > "$staging/.installed-version"
    rm -rf "$ANDROID_ROOT"
    mv "$staging" "$ANDROID_ROOT"
}

# configure_gradle
# Writes the proxy, the trust store, and the Maven mirror for Gradle. Changes
# only the marked block in gradle.properties.
configure_gradle() {
    local address store properties="$GRADLE_HOME_DIR/gradle.properties"
    address="$(proxy_address)"
    mkdir -p "$GRADLE_HOME_DIR/init.d"
    touch "$properties"
    sed -i '/^# BEGIN setup-android-linux$/,/^# END setup-android-linux$/d' "$properties"
    {
        echo "# BEGIN setup-android-linux"
        echo "systemProp.https.proxyHost=${address%:*}"
        echo "systemProp.https.proxyPort=${address##*:}"
        # Use the trust store that the session gives to Java, if there is one.
        for store in ${JAVA_TOOL_OPTIONS:-}; do
            if [[ "$store" == -Djavax.net.ssl.trustStore* ]]; then
                echo "systemProp.${store#-D}"
            fi
        done
        echo "# END setup-android-linux"
    } >> "$properties"

    # Maven Central can refuse requests from shared cloud addresses (HTTP 429).
    cat > "$GRADLE_HOME_DIR/init.d/setup-android-linux.gradle" <<'GRADLE'
// Written by scripts/setup-android-linux.sh. Uses the Google mirror of Maven Central.
def mirror = 'https://maven-central.storage-download.googleapis.com/maven2/'
def useMirror = { repositories ->
    repositories.all { repository ->
        if (repository instanceof MavenArtifactRepository && repository.url.toString().contains('repo.maven.apache.org'))
            repository.setUrl(mirror)
    }
}
beforeSettings { settings ->
    // The mirror is first, because the Gradle plugin portal sends requests to Maven Central.
    settings.pluginManagement.repositories {
        maven { url mirror }
        google()
    }
    useMirror(settings.pluginManagement.repositories)
    useMirror(settings.dependencyResolutionManagement.repositories)
}
GRADLE
    echo "Wrote the Gradle proxy settings to $GRADLE_HOME_DIR."
}

if ! tr -d '\r' < "$REPO_ROOT/ProjectSettings/ProjectVersion.txt" |
    grep -xF "m_EditorVersionWithRevision: $SUPPORTED_UNITY" > /dev/null; then
    echo "error: this script supports only Unity $SUPPORTED_UNITY. Change the versions in it." >&2
    exit 1
fi
if [[ ! -x "$UNITY_ROOT/Editor/Unity" ]]; then
    echo "error: no Unity editor in $UNITY_ROOT. Run scripts/setup-unity-linux.sh first." >&2
    exit 1
fi

if [[ -x "$JDK_DIR/bin/javac" && "$(cat "$MARKER" 2>/dev/null)" == "$SUPPORTED_UNITY" ]]; then
    echo "Android build support is already installed in $ANDROID_ROOT."
else
    if [[ "$EUID" -ne 0 ]]; then
        echo "error: run as root to install packages and write $ANDROID_ROOT" >&2
        exit 1
    fi
    apt-get update -qq
    DEBIAN_FRONTEND=noninteractive apt-get install -y -qq --no-install-recommends \
        openjdk-11-jdk-headless libarchive-tools ca-certificates curl unzip > /dev/null
    install_android
    echo "Installed Android build support in $ANDROID_ROOT."
fi

if [[ -n "${HTTPS_PROXY:-}" ]]; then
    configure_gradle
fi
