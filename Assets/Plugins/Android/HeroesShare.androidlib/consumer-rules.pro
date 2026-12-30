# The app's Java code is shrunk (R8). PlayLogShare.cs calls this method by its name from C#, which R8 can't see.
-keep class androidx.core.content.FileProvider { public static android.net.Uri getUriForFile(...); }
