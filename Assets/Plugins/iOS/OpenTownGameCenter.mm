// Game Center sign-in for OpenTown, shared by iOS, tvOS and macOS. The macOS bundle is built from this
// file by Tools/build_gamecenter_plugin.sh.
#include <sys/resource.h>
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

// What the device says about this process: the figures the system itself judges it by.
#import <mach/mach.h>
#import <os/proc.h>

// The memory the system counts against this app, in bytes: the number it is killed for exceeding.
extern "C" long long OTMemoryUsed(void) {
    task_vm_info_data_t info;
    mach_msg_type_number_t count = TASK_VM_INFO_COUNT;
    return task_info(mach_task_self(), TASK_VM_INFO, (task_info_t)&info, &count) == KERN_SUCCESS ? (long long)info.phys_footprint : 0;
}

// How much more it may take before that happens, in bytes; 0 where the system doesn't say (a Mac).
extern "C" long long OTMemoryLeft(void) {
#if TARGET_OS_OSX
    return 0;
#else
    return (long long)os_proc_available_memory();
#endif
}

// Processor seconds this app has used since it started, over all its threads.
extern "C" double OTCpuSeconds(void) {
    struct rusage used;
    if (getrusage(RUSAGE_SELF, &used) != 0) return 0;
    return used.ru_utime.tv_sec + used.ru_stime.tv_sec + (used.ru_utime.tv_usec + used.ru_stime.tv_usec) / 1e6;
}

// 0 nominal, 1 fair, 2 serious, 3 critical: at serious the device is already slowing itself down.
extern "C" int OTHeat(void) {
    return (int)[NSProcessInfo processInfo].thermalState;
}
