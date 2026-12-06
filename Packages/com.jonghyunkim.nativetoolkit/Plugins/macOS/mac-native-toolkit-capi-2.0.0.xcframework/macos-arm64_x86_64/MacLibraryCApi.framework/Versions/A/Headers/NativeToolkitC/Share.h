/**
 * @file Share.h
 * @brief The sharing service picker and named sharing services.
 *
 * Rules for the whole C ABI (C ABI design part 1, chapter 1): every function may be called from any
 * thread, except ntk_notification_install (main thread only), and none waits for the main thread;
 * completions, events and accepted releases arrive on the main thread; strings are NUL-terminated
 * UTF-8; this header is C99, includes only <stddef.h> and <stdint.h> (through Common.h), and is ASCII only. The
 * declarations are those of Appendix A of the C ABI design part 2 (macOS), which
 * scripts/check_c_abi_contract_mac.py compares with this file.
 */
#ifndef NATIVETOOLKITC_SHARE_H
#define NATIVETOOLKITC_SHARE_H

#if defined(__has_include) && __has_include(<MacLibraryCApi/NativeToolkitC/Common.h>)
#include <MacLibraryCApi/NativeToolkitC/Common.h>
#else
#include "Common.h"
#endif

#ifdef __cplusplus
extern "C" {
#endif

/** @file
   The rules of this header (C ABI design part 1, chapter 1):
   - Every function except ntk_notification_install can be called from any thread, and none waits
     for the main thread. Completions, events and an accepted call's release run on the main thread,
     and never inside the function when you call it on the main thread; called elsewhere, a
     completion can come before the function returns, before an output parameter is visible. Match
     results through user_data.
   - NONE from a function with a completion callback means accepted, and then the callback comes
     exactly once while the process lives. A listener gets zero or more events until it is removed.
     Any other value means rejected: no callback, and release (if not NULL) has already been called
     on your thread. Do not free user_data yourself then. A NULL callback is rejected.
   - Free user_data in release, not when a function returns: after removing a listener off the main
     thread, events can still come until release.
   - Callbacks must not let exceptions escape, and must not block the main thread for long.
   - Strings are NUL-terminated UTF-8; text that is not strict UTF-8 is rejected with
     INVALID_PARAMETER.
   - A struct starts with struct_size (sizeof of the struct you were built with) and reserved0 (0).
     Zero-filled means every field except struct_size; a NULL pointer to an optional struct is the
     same as a zero-filled one.
   - system_code is always 0 on macOS (ntk_last_system_code too).
   - Enumerations can grow: write a default branch. */

/** The error of a share function or callback: one of NTK_SHARE_ERROR_*. The numbers are those of every OS
    (scripts/c_abi_error_numbers.json); macOS never returns some of them. */
typedef int32_t ntk_share_error;
/** The values of ntk_share_error. */
enum {
    NTK_SHARE_ERROR_NONE = 0,
    NTK_SHARE_ERROR_INVALID_PARAMETER = 1,
    NTK_SHARE_ERROR_NOT_INITIALIZED = 2,
    NTK_SHARE_ERROR_NOT_SUPPORTED = 3,
    NTK_SHARE_ERROR_UNKNOWN = 4,
    NTK_SHARE_ERROR_OUT_OF_MEMORY = 5,
    NTK_SHARE_ERROR_NOT_FOREGROUND = 6,
    NTK_SHARE_ERROR_EMPTY_CONTENT = 7,
    NTK_SHARE_ERROR_NO_SHARE_TARGET = 8,
    NTK_SHARE_ERROR_FILE_NOT_FOUND = 9,
    NTK_SHARE_ERROR_ILLEGAL_FILE_ACCESS = 10,
    NTK_SHARE_ERROR_INVALID_MIME_TYPE = 11,
    NTK_SHARE_ERROR_DIRECT_SHARE_REGISTRATION_FAILED = 12,
    NTK_SHARE_ERROR_EMPTY_ID_LIST = 13,
    NTK_SHARE_ERROR_EMPTY_FILE_LIST = 14,
    NTK_SHARE_ERROR_INVALID_ICON = 15,
    NTK_SHARE_ERROR_INVALID_CHOOSER_ACTION = 16,
    NTK_SHARE_ERROR_INVALID_URI = 17,
    NTK_SHARE_ERROR_IMAGE_LOAD_FAILED = 18,
    NTK_SHARE_ERROR_SHOW_FAILED = 19,
    NTK_SHARE_ERROR_CANCELED_BY_SYSTEM = 20,
    NTK_SHARE_ERROR_ACTIVITY_FAILED = 21
};

/** What an item is. */
typedef int32_t ntk_share_item_kind;
/** The values of ntk_share_item_kind. */
enum {
    NTK_SHARE_ITEM_TEXT = 0,
    NTK_SHARE_ITEM_URL = 1,
    NTK_SHARE_ITEM_IMAGE_FILE = 2,
    NTK_SHARE_ITEM_FILE = 3
};

/** The result of a share. Owned by the receiver: free it with ntk_share_result_free. */
typedef struct ntk_share_result ntk_share_result;

#pragma pack(push, 8)
/** An item to share: kind, and value (required): the text, the URL, or the path of the image or the file. */
typedef struct ntk_share_item {
    uint32_t struct_size;
    uint32_t reserved0;
    ntk_share_item_kind kind;
    uint32_t reserved1;
    const char* value;
} ntk_share_item;

/** A share with the picker: the items (at least one; 0 is EMPTY_CONTENT) and the titles of services not to
    offer (NULL and 0 exclude none). */
typedef struct ntk_share_request {
    uint32_t struct_size;
    uint32_t reserved0;
    const ntk_share_item* items;
    size_t item_count;
    const char* const* excluded_service_titles;
    size_t excluded_service_title_count;
} ntk_share_request;

/** A share with a named service: the items, the recipients and the subject (NULL for none), for the
    services that use them. */
typedef struct ntk_share_service_request {
    uint32_t struct_size;
    uint32_t reserved0;
    const ntk_share_item* items;
    size_t item_count;
    const char* const* recipients;
    size_t recipient_count;
    const char* subject;
} ntk_share_service_request;
#pragma pack(pop)

/** Completes a share. result is NULL unless error is NONE. A share cannot be cancelled. A service that
    never reports a result is outside the contract: the share stays in progress, and later shares fail with
    SHOW_FAILED. */
typedef void (NTK_CALL *ntk_share_result_fn)(void* user_data, ntk_share_error error, uint32_t system_code, ntk_share_result* result);

/** Shows the sharing service picker on the content view of the foreground window, after the dialogs before
    it. While another share was accepted and has not completed, the completion is SHOW_FAILED right after
    acceptance (the return value is NONE); in the background, the completion is NOT_FOREGROUND. The entry checks
    the callback, then the request: no item is EMPTY_CONTENT, before the items are read. */
ntk_share_error NTK_CALL ntk_share_content_async(const ntk_share_request* request, ntk_share_result_fn callback, void* user_data, ntk_release_fn release);
/** Shares with the service named service_name (an NSSharingService name), with the same rules as
    ntk_share_content_async. service_name NULL or "" is INVALID_PARAMETER, checked after the callback and before
    the request; an unknown name completes with NO_SHARE_TARGET. recipients may be NULL when recipient_count is
    0. */
ntk_share_error NTK_CALL ntk_share_with_service_async(const char* service_name, const ntk_share_service_request* request, ntk_share_result_fn callback, void* user_data, ntk_release_fn release);
/** 1 when the share completed, 0 when the user closed the picker or cancelled the service, and for NULL. */
int32_t         NTK_CALL ntk_share_result_completed(const ntk_share_result* result);
/** The title of the service chosen; NULL when none. */
const char*     NTK_CALL ntk_share_result_service_name(const ntk_share_result* result, size_t* out_size);
/** Releases the result. Does nothing for NULL. */
void            NTK_CALL ntk_share_result_free(ntk_share_result* result);

#ifdef __cplusplus
}
#endif
#endif
