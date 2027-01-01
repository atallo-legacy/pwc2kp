# PWC2KP - Password Corral to KeePass

**The only known tool that migrates your Password Corral passwords to KeePass and keeps the folders (groups).**

The traditional method, the CSV export of Password Corral itself, [leaves the groups out](https://sourceforge.net/p/keepass/feature-requests/1814/): all the passwords end up mixed together and have to be sorted again by hand. PWC2KP exports every entry with the full path of its group, so the whole folder tree is recreated when it is imported.

It generates a CSV file that can be imported into KeePass, KeePassXC and, in general, almost any password manager.

This is a small, unpretentious program: I wrote it, used it to migrate my own passwords and published it in case someone else has the same need. If you would like a new feature, let me know and I will gladly consider it. Please don't make unnecessary forks.

* Password Corral: http://www.cygnusproductions.com/freeware/pc.asp
* KeePass: https://keepass.info/

## Requirements

* Windows
* .NET Framework 4.8 (already included in Windows 10 since version 1903, and in Windows 11)

## Download

https://github.com/atallo/pwc2kp/releases

The program is a single `.exe` file and needs no installation.

## Usage

**Make a backup of your Password Corral data first.**

1. Open Password Corral and log in.
2. Run PWC2KP and choose the file to export to.
3. Press **Export** and wait. It takes a little more than two seconds per group. Don't use Password Corral until it finishes.
4. Import the CSV file into your password manager.
5. Check that everything has been imported.
6. **Delete the CSV file.** It contains all your passwords without encryption.

If Password Corral is running as administrator, PWC2KP must be run as administrator too.

### Importing into KeePass 2.x

Choose **File > Import > Generic CSV Importer** and use these settings:

* Encoding: UTF-8.
* Don't interpret `\` as an escape character. Otherwise, passwords that contain it would be changed.
* The first row is not a header.
* Fields, in this order: Group (with `/` as the separator), Title, User Name, Password, URL, Notes and Ignore.

## What is exported

| Column | Content |
| --- | --- |
| 1. Group | Full path of the group, such as `Root/Internet/Forums` |
| 2. Title | Description |
| 3. Username | Username, or the email if there is no username |
| 4. Password | Password |
| 5. URL | Internet URL |
| 6. Notes | Notes, preceded by the email if it was not used as the username |
| 7. Date | Always `1970-01-01` |

* KeePass has no email field, so the email is moved to the username or to the notes. It is left out if it only repeats the username or the end of the group name.
* A `/` in the name of a group is replaced with `-`, because `/` separates the groups in the path.
* **Expiration dates are not exported.**

## Security and antivirus warnings

PWC2KP works offline and only writes the CSV file you choose. It reads the passwords from the window of Password Corral while it is open. To do so it has to access the memory of another program, a technique that some malware also uses.

For that reason, some antivirus programs wrongly detected the first version as a hacking tool or a Trojan. Those false positives have since been corrected, but a new version is a different file and could be flagged again until it becomes known.

If you don't trust the download, you can read the source code, which is short, and build it yourself. You can also run it in a virtual machine.

## Building

Open `pwc2kp.sln` in Visual Studio 2017 or later and build it, or run:

```
msbuild pwc2kp.sln /p:Configuration=Release
```

The result is `src\bin\Release\FullExportPwc.exe`. There are no external dependencies. It must be built as a 32-bit program (the project already does so) because Password Corral is one.

To keep antivirus warnings to a minimum, don't compress, pack or obfuscate the `.exe` file, and check it on [VirusTotal](https://www.virustotal.com/) before publishing a release.

## Changes

### 0.02

* The last group is now exported correctly. It is no longer necessary to create a junk group at the end.
* Long texts are no longer cut off at 300 characters, and the spaces around a password are kept.
* The export no longer depends on which window is active, and stops if the selected group changes.
* Clear error messages when Password Corral is not open or the file can't be written.
* The ManagedWinapi library is no longer needed: the program is a single file.

### 0.01

* First version.

## License

[MIT](LICENSE)
