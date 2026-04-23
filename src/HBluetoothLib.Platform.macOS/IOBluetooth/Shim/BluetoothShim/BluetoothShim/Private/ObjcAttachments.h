//
//  Hooks.h
//  BluetoothShim
//
//  Created by Kendrick on 04/06/26.
//

OBHHookClass(CBClassicManager, CBClassicManagerHook)

@implementation CBClassicManagerHook
- (CBClassicPeer *) classicPeerWithInfo:(NSDictionary *)info {
    CBClassicPeer* peer = [super classicPeerWithInfo:info];
    if ([[peer addressString] length] == 0)
        return nil;

    return peer;
}
@end
