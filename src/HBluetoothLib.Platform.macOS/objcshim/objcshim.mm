#include <stdlib.h>
#include <dispatch/dispatch.h>
#include "xamarin/xamarin.h"

typedef void (init_cocoa_func) (void);
extern "C" void xamarin_initialize_cocoa_threads (init_cocoa_func *func);

@interface XamarinGCSupport : NSObject {
}
- (id) init;
- (void) start;
@end

static XamarinGCSupport* gc;

static dispatch_once_t xamarin_init_once;
static dispatch_once_t xamarin_deinit_once;

static CFRunLoopObserverRef observer;

void initialize() {
    GCHandle exception_gchandle = NULL;
    
    xamarin_setup ();
    xamarin_bridge_setup ();
    
    xamarin_initialize_cocoa_threads (NULL);
    
    xamarin_vm_initialize ();
    xamarin_bridge_initialize ();
    
    xamarin_initialize ();
    
    if (xamarin_register_assemblies != NULL)
        xamarin_register_assemblies ();
    
    (void)exception_gchandle;
    
    gc = [[XamarinGCSupport alloc] init];
}

void release() {
    [gc release];
    
    xamarin_release_static_dictionaries ();
    
    xamarin_bridge_shutdown ();
}

typedef void (on_init_func) (void);

OBJC_EXPORT void _lib_initialize (on_init_func *func);
void _lib_initialize (on_init_func *func)
{
    dispatch_once (&xamarin_init_once, ^{
        NSAutoreleasePool* pool = [[NSAutoreleasePool alloc] init];
        
        initialize();
        
        observer = CFRunLoopObserverCreateWithHandler(kCFAllocatorDefault,
                                                      kCFRunLoopEntry | kCFRunLoopExit,
                                                      NO, 0,
                                                      ^(CFRunLoopObserverRef observer, CFRunLoopActivity activity) {
            if (activity == kCFRunLoopEntry) {
                if (func != NULL)
                    func();
            }
        });
        CFRunLoopAddObserver(CFRunLoopGetMain(), observer, kCFRunLoopDefaultMode);
        
        [pool drain];
    });
}

OBJC_EXPORT void _lib_release();
void _lib_release() {
    dispatch_once(&xamarin_deinit_once, ^{
        NSAutoreleasePool* pool = [[NSAutoreleasePool alloc] init];
        
        CFRunLoopRemoveObserver(CFRunLoopGetMain(), observer, kCFRunLoopDefaultMode);
        release();
        
        [pool drain];
    });
}
