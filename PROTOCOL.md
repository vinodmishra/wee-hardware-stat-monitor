# How the app and a display talk

The display decides what it wants to know. The app asks for that list, the user chooses a sensor for every field, and from then on the app only sends the values.

Both sides send lines of ASCII that end with a line feed. The parts of a line are separated by `|`. At the end is a `*` and a checksum: the XOR of all characters before the `*`, as two uppercase hexadecimal digits. Ignore lines with a wrong checksum, as boards often write something else when they start.

## The app asks
```
?*3F
```

It does so when it opens the port. It tries the baud rate of the settings first, then 115200 and 9600, for 1.5 seconds each.

## The display answers
```
H|1|ESP32-2432S032|8A92|3*37
F|0|CN|CPU name||T*32
F|1|CT|CPU temperature|C|0*65
F|2|CL|CPU load|%|0*72
```

The first line has the version of the protocol, the name of the display, an id for the list of fields and the number of fields. The id can be any short text, but has to change when a field changes. A hash of all fields works well.

Every field has a line with
- its number, counting from 0
- its key, for which the app remembers the sensor. Keep it the same between versions
- a description for the user
- the unit, which can be empty. The app shows it, but doesn't convert anything
- the number of decimals, or `T` for a text such as the name of the CPU

Also send this when the display starts, and when a line comes in that isn't the question and has no values for this list. Do the latter at most once every few seconds.

## The app sends values
```
V|8A92|AMD Ryzen 9 5900X|69|10*75
```

After the id of the list come the values, in the order of the fields. A value is empty if there is none. If the id is another one, the display has changed in the meantime: don't use the values and send the list again.

## Known keys
The setup finds sensors for these by itself. For other keys the user has to choose one.

| Key | Value | Key | Value |
| --- | --- | --- | --- |
| `CN` | CPU name | `GN` | GPU name |
| `CT` | CPU temperature | `GT` | GPU temperature |
| `CL` | CPU load in % | `GL` | GPU load in % |
| `CC` | CPU clock in MHz | `GCC` | GPU clock in MHz |
| `CP` | CPU power in W | `GP` | GPU power in W |
| `RL` | Memory load in % | `GML` | GPU memory load in % |
| `RU` | Memory used in GB | `GMU` | GPU memory used in MB |
| `RA` | Memory available in GB | `GMT` | GPU memory in MB |
| `EDS` | Download speed in bytes/s | `GMC` | GPU memory clock in MHz |
| `EUS` | Upload speed in bytes/s | `FSR` | GPU fan in RPM |
| `OSDT` | Temperature of the system drive | `GFSL` | GPU fan in % |

## Displays that don't answer
They get all stats the user added as `Name1:Value1#Name2:Value2#|`, at the baud rate of the settings. A stat without a value is 0. Older firmware uses this.
