# PWC2KP - Password Corral to KeePass

**The only known tool that migrates your Password Corral passwords to KeePass and keeps the folders (groups).**

The traditional method, the CSV export of Password Corral itself, [leaves the groups out](https://sourceforge.net/p/keepass/feature-requests/1814/): all the passwords end up mixed together and have to be sorted again by hand. PWC2KP exports every entry with the full path of its group, so the whole folder tree is recreated when it is imported.

It can be used to migrate to **most modern password managers**, not only to KeePass:

* Directly, if they can import a generic CSV file, like KeePass and KeePassXC. Some need specific column names or a different column order.
* Through KeePass, in the other cases: import the CSV file into KeePass first and then use the "import from KeePass" option that many others have, such as [Bitwarden](https://bitwarden.com/help/import-from-keepass/).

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
2. Check that Password Corral shows your data unencrypted. It can also show it encrypted on the screen, and it is exported exactly as you see it.
3. If you have many groups, increase or disable the time-out that locks Password Corral after a period of inactivity. If it locks, the export stops with an error.
4. Run PWC2KP and choose the file to export to.
5. Press **Export** and wait. It takes a little more than two seconds per group. Don't use Password Corral until it finishes.
6. Import the CSV file into your password manager.
7. Check that everything has been imported.
8. **Delete the CSV file.** It contains all your passwords without encryption.

If Password Corral is running as administrator, PWC2KP must be run as administrator too.

### Importing into KeePass 2.x

Choose **File > Import > Generic CSV Importer** and use these settings:

* Encoding: UTF-8.
* Don't interpret `\` as an escape character. Otherwise, passwords that contain it would be changed.
* The first row is not a header.
* Fields, in this order: Group (with `/` as the separator), Title, User Name, Password, URL, Notes, Ignore and Expiry Time.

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
| 8. Expiration | Expiration date as `yyyy-mm-dd`, or empty if the password doesn't expire |

* KeePass has no email field, so the email is moved to the username or to the notes. It is left out if it only repeats the username or the end of the group name.
* A `/` in the name of a group is replaced with `-`, because `/` separates the groups in the path.
* Password Corral shows the expiration dates as text, so their format is deduced: the one of Windows if it is valid for all of them or, if not, month/day/year or day/month/year. If none is valid, the dates are added to the notes as they are. Check some of them after importing.
* Not all password managers support expiration dates. For example, the CSV import of KeePassXC ignores them.

## Is it safe?

Yes. PWC2KP has no viruses, and you don't have to take my word for it:

* **It is checked on VirusTotal.** None of its 93 security vendors detects anything in the download of version 0.02 ([see the report](https://www.virustotal.com/gui/url/b0e5a48e81a9a048a95af6b504276b598ac5836d16ff9743a69362718b0fa124)). The notes of the [latest release](https://github.com/atallo/pwc2kp/releases/latest) include the link to check its download.
* **Your passwords don't leave your computer.** The program doesn't connect to the Internet. It only writes the CSV file you choose.
* **It changes nothing.** It doesn't modify your Password Corral data, needs no installation and leaves nothing running.
* **All the source code is here.** It is short, has no external dependencies and you can [build it yourself](#building).

You may find old comments about antivirus warnings. They were false positives of the first version: PWC2KP reads the passwords from the window of Password Corral, and some antivirus programs distrust any unknown program that reads the window of another one. If yours ever shows a warning, check that the SHA-256 of the file is the one in the release notes.

## Building

Open `pwc2kp.sln` in Visual Studio 2017 or later and build it, or run:

```
msbuild pwc2kp.sln /p:Configuration=Release
```

The result is `src\bin\Release\FullExportPwc.exe`. There are no external dependencies. It must be built as a 32-bit program (the project already does so) because Password Corral is one.

Releases contain the `.exe` file exactly as it is built, without packing or obfuscating it.

## Changes

### 0.03

* The expiration dates are exported.
* The export stops if Password Corral locks itself. In version 0.02, the remaining groups could be exported without entries.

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
