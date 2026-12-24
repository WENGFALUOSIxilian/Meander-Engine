# ME 公开发行构建与签名（0.1.0A2）

ME 0.1.0A2 / MGS 0.1.0。公开分发 APK 使用 C# / .NET for Android，
Release、net11.0-android、android-arm64、最低 API 24，
ApplicationTitle Meander Engine、ApplicationId com.meander.me、
VersionName 0.1.0A2、VersionCode 2、APK Signature Scheme V2 + V3。
不要复制测试专用 QA 源码或 IME 资源到应用工程。

## 签名身份
- 长期发行密钥别名：`me-release`（PKCS#12；RSA 3072）。
- 公开证书 SHA-256：
  `525a94e69a6dc01008500b0cda670eb4c30e7f8102d0d516d1c64158199f49e2`。
- 保持包名和发行签名，可使后续版本覆盖安装；VersionCode 必须随发行递增。
- `MeTestBuild=true` 始终为独立测试包 `com.meander.me.test`；禁止用于公开发行。
  A1 已交付测试包不能覆盖为公开包，必须保留两个独立数据沙箱。
- 不要将密钥库或密码放进仓库、日志、GitHub Release 附件。备份加密密钥库，
  单独保管密码，并核对上述公开指纹。密钥丢失将破坏后续覆盖安装兼容性。

## 构建
使用安装好的 .NET for Android SDK 与 Android SDK/JDK；在受信任机器上提供外部
签名文件路径与由安全存储读取的密码环境变量。下列占位符仅作示例，
具体凭据不应写到命令行、源码或日志。

```sh
dotnet build ME01A1/ME01A1.csproj -c Release -f net11.0-android \
  -p:RuntimeIdentifiers=android-arm64 -p:RuntimeIdentifier=android-arm64 \
  -p:MeTestBuild=false -p:AndroidKeyStore=true \
  -p:AndroidSigningKeyStore="$ME_RELEASE_KEYSTORE" \
  -p:AndroidSigningKeyAlias=me-release \
  -p:AndroidSigningKeyPass=env:ME_RELEASE_PASSWORD \
  -p:AndroidSigningStorePass=env:ME_RELEASE_PASSWORD \
  -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
```

正常 APK 位于版本对应 Release/RID 输出目录，命名为 com.meander.me-Signed.apk。
不要发布未签名 APK、测试版或 QA instrumentation。
必须核对实际 APK：

```sh
apksigner verify --verbose --print-certs com.meander.me-Signed.apk
aapt dump badging com.meander.me-Signed.apk
unzip -t com.meander.me-Signed.apk
sha256sum com.meander.me-Signed.apk
```

确保 v2/v3 同时通过、指纹一致、包名和版本正确、ABI 仅 arm64-v8a、
无 debuggable、QA Activity/IME。只在审查及人工真机验收后公开。
参见 [Android 签名文档](https://developer.android.com/studio/publish/app-signing)
和 [.NET Android 构建属性](https://learn.microsoft.com/dotnet/android/building-apps/build-properties)。
