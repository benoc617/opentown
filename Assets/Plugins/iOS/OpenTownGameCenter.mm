// Game Center sign-in for OpenTown, shared by iOS, tvOS and macOS. The macOS bundle is built from this
// file by Tools/build_gamecenter_plugin.sh.
#import <GameKit/GameKit.h>
#import <TargetConditionals.h>

#if !TARGET_OS_OSX
extern UIViewController *UnityGetGLViewController(void);
#endif

static NSString *result;
static BOOL asked, refused;

static void Finish(NSString *text) {
    @synchronized ([GKLocalPlayer class]) { result = text; }
}

// What a server needs to check who this is: the player, and Apple's signature over them.
static void Fetch(void) {
    GKLocalPlayer *player = GKLocalPlayer.localPlayer;
    [player fetchItemsForIdentityVerificationSignature:^(NSURL *url, NSData *signature, NSData *salt, uint64_t timestamp, NSError *error) {
        if (error != nil || url == nil) return Finish([NSString stringWithFormat:@"error\n%@", error.localizedDescription ?: @"Game Center gave no identity"]);
        NSString *name = [player.displayName stringByReplacingOccurrencesOfString:@"\n" withString:@" "];
        Finish([@[@"ok", player.teamPlayerID, name, url.absoluteString, [NSString stringWithFormat:@"%llu", timestamp],
                  [salt base64EncodedStringWithOptions:0], [signature base64EncodedStringWithOptions:0]] componentsJoinedByString:@"\n"]);
    }];
}

extern "C" void OTGameCenterBegin(void) {
    Finish(nil);
    dispatch_async(dispatch_get_main_queue(), ^{
        GKLocalPlayer *player = GKLocalPlayer.localPlayer;
        if (player.isAuthenticated) return Fetch();
        // The handler may only be set once; Game Center calls it again whenever sign-in changes. Asked again
        // while its sheet is still up, the answer is still on its way; after a refusal, only Settings can help.
        if (asked && refused) return Finish(@"error\nSign in to Game Center in Settings, then try again");
        if (asked) return;
        asked = YES;
#if TARGET_OS_OSX
        player.authenticateHandler = ^(NSViewController *screen, NSError *error) {
            if (screen != nil) {
                GKDialogController *dialog = GKDialogController.sharedDialogController;
                dialog.parentWindow = NSApp.mainWindow;
                [dialog presentViewController:(NSViewController<GKViewController> *)screen];
                return;
            }
#else
        player.authenticateHandler = ^(UIViewController *screen, NSError *error) {
            if (screen != nil) return [UnityGetGLViewController() presentViewController:screen animated:YES completion:nil];
#endif
            refused = !GKLocalPlayer.localPlayer.isAuthenticated;
            if (!refused) return Fetch();
            Finish([NSString stringWithFormat:@"error\n%@", error.localizedDescription ?: @"Not signed in to Game Center"]);
        };
    });
}

// Null while still waiting. The caller frees the text.
extern "C" const char *OTGameCenterResult(void) {
    @synchronized ([GKLocalPlayer class]) { return result == nil ? NULL : strdup(result.UTF8String); }
}
