# FishyUnityTransport in PenguinCar

Source is [FishyUnityTransport revision 08756d9](https://github.com/ooonush/FishyUnityTransport/tree/08756d9733a556018041e52fcb9d2a6035346aeb/Assets/FishNet/Plugins/FishyUnityTransport). The MIT license and Unity asset metadata are included.

The local change in `HandleTransportDataEvent` discards queued messages during shutdown. The upstream transport throws if a data event is drained after the connection state changes. When updating this package, verify host shutdown and guest disconnect while snapshots are arriving.
