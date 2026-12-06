/**
 * @file Clipboard.h
 * @brief Pasteboards: writing, reading, detection, named and unique pasteboards, and change events.
 *
 * Rules for the whole C ABI (C ABI design part 1, chapter 1): every function may be called from any
 * thread, except ntk_notification_install (main thread only), and none waits for the main thread;
 * completions, events and accepted releases arrive on the main thread; strings are NUL-terminated
 * UTF-8; this header is C99, includes only <stddef.h> and <stdint.h> (through Common.h), and is ASCII only. The
 * declarations are those of Appendix A of the C ABI design part 2 (macOS), which
 * scripts/check_c_abi_contract_mac.py compares with this file.
 */
#ifndef NATIVETOOLKITC_CLIPBOARD_H
#define NATIVETOOLKITC_CLIPBOARD_H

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

/** The error of a clipboard function or callback: one of NTK_CLIPBOARD_ERROR_*. The numbers are those of
    every OS (scripts/c_abi_error_numbers.json); macOS never returns some of them. */
typedef int32_t ntk_clipboard_error;
/** The values of ntk_clipboard_error. */
enum {
    NTK_CLIPBOARD_ERROR_NONE = 0,
    NTK_CLIPBOARD_ERROR_INVALID_PARAMETER = 1,
    NTK_CLIPBOARD_ERROR_NOT_INITIALIZED = 2,
    NTK_CLIPBOARD_ERROR_NOT_SUPPORTED = 3,
    NTK_CLIPBOARD_ERROR_UNKNOWN = 4,
    NTK_CLIPBOARD_ERROR_OUT_OF_MEMORY = 5,
    NTK_CLIPBOARD_ERROR_EMPTY_CONTENT = 6,
    NTK_CLIPBOARD_ERROR_EMPTY_ITEMS = 7,
    NTK_CLIPBOARD_ERROR_INVALID_URI = 8,
    NTK_CLIPBOARD_ERROR_UNAVAILABLE = 9,
    NTK_CLIPBOARD_ERROR_READ_NOT_ALLOWED = 10,
    NTK_CLIPBOARD_ERROR_SECURITY = 11,
    NTK_CLIPBOARD_ERROR_EMPTY_PATTERNS = 12,
    NTK_CLIPBOARD_ERROR_INVALID_TYPE = 13,
    NTK_CLIPBOARD_ERROR_INVALID_NAME = 14,
    NTK_CLIPBOARD_ERROR_INVALID_COLOR = 15,
    NTK_CLIPBOARD_ERROR_INVALID_IMAGE_DATA = 16,
    NTK_CLIPBOARD_ERROR_INVALID_EXPIRATION = 17,
    NTK_CLIPBOARD_ERROR_CONTENT_TOO_LARGE = 18,
    NTK_CLIPBOARD_ERROR_FILE_NOT_FOUND = 19,
    NTK_CLIPBOARD_ERROR_IMAGE_LOAD_FAILED = 20,
    NTK_CLIPBOARD_ERROR_IMAGE_ENCODE_FAILED = 21,
    NTK_CLIPBOARD_ERROR_CANNOT_REMOVE_GENERAL = 22,
    NTK_CLIPBOARD_ERROR_NO_MATCHING_ITEM = 23,
    NTK_CLIPBOARD_ERROR_LOAD_FAILED = 24,
    NTK_CLIPBOARD_ERROR_UNEXPECTED_TYPE = 25,
    NTK_CLIPBOARD_ERROR_FILE_COPY_FAILED = 26,
    NTK_CLIPBOARD_ERROR_CANCELED = 27,
    NTK_CLIPBOARD_ERROR_TIMED_OUT = 28,
    NTK_CLIPBOARD_ERROR_DETECTION_FAILED = 29,
    NTK_CLIPBOARD_ERROR_WRITE_REJECTED = 30,
    NTK_CLIPBOARD_ERROR_OWNERSHIP_LOST = 31
};

/** Which pasteboard: the general one, a named one, or a unique one the library created. */
typedef int32_t ntk_clipboard_scope_kind;
/** The values of ntk_clipboard_scope_kind. */
enum {
    NTK_CLIPBOARD_SCOPE_GENERAL = 0,
    NTK_CLIPBOARD_SCOPE_NAMED = 1,
    NTK_CLIPBOARD_SCOPE_UNIQUE = 2
};

/** A set of detection patterns: bits of NTK_CLIPBOARD_PATTERN_* (the names and bits of iOS). 0 is
    EMPTY_PATTERNS and an unknown bit INVALID_PARAMETER. */
typedef uint32_t ntk_clipboard_patterns;
/** The values of ntk_clipboard_patterns. */
enum {
    NTK_CLIPBOARD_PATTERN_PROBABLE_WEB_URL = 1u << 0,
    NTK_CLIPBOARD_PATTERN_PROBABLE_WEB_SEARCH = 1u << 1,
    NTK_CLIPBOARD_PATTERN_NUMBER = 1u << 2,
    NTK_CLIPBOARD_PATTERN_LINK = 1u << 3,
    NTK_CLIPBOARD_PATTERN_EMAIL_ADDRESS = 1u << 4,
    NTK_CLIPBOARD_PATTERN_PHONE_NUMBER = 1u << 5,
    NTK_CLIPBOARD_PATTERN_POSTAL_ADDRESS = 1u << 6,
    NTK_CLIPBOARD_PATTERN_CALENDAR_EVENT = 1u << 7,
    NTK_CLIPBOARD_PATTERN_FLIGHT_NUMBER = 1u << 8,
    NTK_CLIPBOARD_PATTERN_MONEY_AMOUNT = 1u << 9,
    NTK_CLIPBOARD_PATTERN_SHIPMENT_TRACKING_NUMBER = 1u << 10
};

/** What ntk_clipboard_detect_metadata_async found: bits of NTK_CLIPBOARD_METADATA_*. */
typedef uint32_t ntk_clipboard_metadata_types;
/** The values of ntk_clipboard_metadata_types. */
enum {
    NTK_CLIPBOARD_METADATA_CONTENT_TYPE = 1u << 0
};

/** How the system lets this app read a pasteboard (macOS 15.4 and later; UNAVAILABLE before). */
typedef int32_t ntk_clipboard_access_behavior;
/** The values of ntk_clipboard_access_behavior. */
enum {
    NTK_CLIPBOARD_ACCESS_DEFAULT = 0,
    NTK_CLIPBOARD_ACCESS_ASK = 1,
    NTK_CLIPBOARD_ACCESS_ALWAYS_ALLOW = 2,
    NTK_CLIPBOARD_ACCESS_ALWAYS_DENY = 3,
    NTK_CLIPBOARD_ACCESS_UNAVAILABLE = 4
};

/** What ntk_clipboard_read_async read. Owned by the receiver: free it with ntk_clipboard_read_result_free. */
typedef struct ntk_clipboard_read_result ntk_clipboard_read_result;
/** The types on a pasteboard, without their data. Owned by the receiver: free it with
    ntk_clipboard_snapshot_free. */
typedef struct ntk_clipboard_snapshot ntk_clipboard_snapshot;
/** One change of a pasteboard, passed to a change listener. Owned by the receiver: free it with
    ntk_clipboard_change_free. */
typedef struct ntk_clipboard_change ntk_clipboard_change;
/** A change listener, from ntk_clipboard_add_change_listener_async until ntk_clipboard_listener_remove. */
typedef struct ntk_clipboard_listener ntk_clipboard_listener;

#pragma pack(push, 8)
/** A pasteboard. kind GENERAL (name NULL), NAMED (name is the pasteboard's name) or UNIQUE (name is the
    name the library gave it). NULL and zero-filled mean the general pasteboard. */
typedef struct ntk_clipboard_scope {
    uint32_t struct_size;
    uint32_t reserved0;
    ntk_clipboard_scope_kind kind;
    uint32_t reserved1;
    const char* name;
} ntk_clipboard_scope;

/** One type of an item: type is a uniform type identifier, data and size its bytes (data may be NULL when
    size is 0). */
typedef struct ntk_clipboard_representation {
    uint32_t struct_size;
    uint32_t reserved0;
    const char* type;
    const uint8_t* data;
    size_t size;
} ntk_clipboard_representation;

/** One item: its representations, at least one, each type once. */
typedef struct ntk_clipboard_item {
    uint32_t struct_size;
    uint32_t reserved0;
    const ntk_clipboard_representation* representations;
    size_t representation_count;
} ntk_clipboard_item;

/** What to write: the items, at least one (0 is EMPTY_CONTENT). */
typedef struct ntk_clipboard_write_content {
    uint32_t struct_size;
    uint32_t reserved0;
    const ntk_clipboard_item* items;
    size_t item_count;
} ntk_clipboard_write_content;

/** How to write. not_local_only 0 keeps the content on this Mac (the default). NULL and zero-filled are the
    defaults. */
typedef struct ntk_clipboard_write_options {
    uint32_t struct_size;
    uint32_t reserved0;
    uint8_t not_local_only;
    uint8_t reserved1[7];
} ntk_clipboard_write_options;

/** What ntk_clipboard_append_async appends to: the scope given to the write (NULL is the general
    pasteboard) and the change count its completion reported. Another write since then is OWNERSHIP_LOST. */
typedef struct ntk_clipboard_ownership {
    uint32_t struct_size;
    uint32_t reserved0;
    const ntk_clipboard_scope* scope;
    int64_t change_count;
} ntk_clipboard_ownership;

/** A pasteboard to create: kind NAMED with name, or UNIQUE with name NULL. */
typedef struct ntk_clipboard_create_request {
    uint32_t struct_size;
    uint32_t reserved0;
    ntk_clipboard_scope_kind kind;
    uint32_t reserved1;
    const char* name;
} ntk_clipboard_create_request;
#pragma pack(pop)

/** Completes an operation with no value. */
typedef void (NTK_CALL *ntk_clipboard_done_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code);
/** Completes a write or a clear: change_count is the pasteboard's change count after it, -1 on a failure. */
typedef void (NTK_CALL *ntk_clipboard_change_count_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code, int64_t change_count);
/** Completes ntk_clipboard_read_async. result is NULL unless error is NONE; a pasteboard with no item gives
    a result with no item. The general pasteboard that the system did not let this app read reads as empty. */
typedef void (NTK_CALL *ntk_clipboard_read_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code, ntk_clipboard_read_result* result);
/** Completes ntk_clipboard_read_data_async. data is NULL when the type is not on the pasteboard (error
    NONE) or on a failure; empty data is an ntk_bytes of size 0. */
typedef void (NTK_CALL *ntk_clipboard_bytes_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code, ntk_bytes* data);
/** Completes ntk_clipboard_get_snapshot_async. snapshot is NULL unless error is NONE. */
typedef void (NTK_CALL *ntk_clipboard_snapshot_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code, ntk_clipboard_snapshot* snapshot);
/** Completes ntk_clipboard_create_pasteboard_async: the kind and the name of the new pasteboard. name is
    NULL unless error is NONE; free it with ntk_string_free. */
typedef void (NTK_CALL *ntk_clipboard_scope_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code, ntk_clipboard_scope_kind kind, ntk_string* name);
/** Completes ntk_clipboard_detect_patterns_async: the patterns found. request_id is the one written to
    out_request_id. CANCELED after ntk_clipboard_cancel_detection. */
typedef void (NTK_CALL *ntk_clipboard_patterns_fn)(void* user_data, uint64_t request_id, ntk_clipboard_error error, uint32_t system_code, ntk_clipboard_patterns patterns);
/** Completes ntk_clipboard_detect_values_async: the values found, as JSON (the keys of C ABI design part 2,
    6.1; sorted). values_json is NULL unless error is NONE; free it with ntk_string_free. READ_NOT_ALLOWED
    when the system did not let this app read the content. */
typedef void (NTK_CALL *ntk_clipboard_values_fn)(void* user_data, uint64_t request_id, ntk_clipboard_error error, uint32_t system_code, ntk_string* values_json);
/** Completes ntk_clipboard_detect_metadata_async: the metadata found and, with CONTENT_TYPE, the type (NULL
    otherwise; free it with ntk_string_free). */
typedef void (NTK_CALL *ntk_clipboard_metadata_fn)(void* user_data, uint64_t request_id, ntk_clipboard_error error, uint32_t system_code, ntk_clipboard_metadata_types types, ntk_string* content_type);
/** Completes ntk_clipboard_get_access_behavior_async. */
typedef void (NTK_CALL *ntk_clipboard_access_behavior_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code, ntk_clipboard_access_behavior behavior);
/** Completes ntk_clipboard_check_foreground_change_async: changed is 1 when the change count differs from the
    last check. */
typedef void (NTK_CALL *ntk_clipboard_bool_fn)(void* user_data, ntk_clipboard_error error, uint32_t system_code, int32_t changed);
/** An event of a change listener. Free change with ntk_clipboard_change_free. */
typedef void (NTK_CALL *ntk_clipboard_change_fn)(void* user_data, ntk_clipboard_change* change);

/** Replaces the content of a pasteboard. options and scope may be NULL (local only; the general
    pasteboard). The completion gets the change count, to pass to ntk_clipboard_append_async in
    ntk_clipboard_ownership. */
ntk_clipboard_error NTK_CALL ntk_clipboard_copy_async(const ntk_clipboard_write_content* content, const ntk_clipboard_write_options* options, const ntk_clipboard_scope* scope, ntk_clipboard_change_count_fn callback, void* user_data, ntk_release_fn release);
/** Adds items to what this app wrote. ownership is required; when another write came after the one its
    change count is from, the completion gets OWNERSHIP_LOST. */
ntk_clipboard_error NTK_CALL ntk_clipboard_append_async(const ntk_clipboard_write_content* content, const ntk_clipboard_ownership* ownership, ntk_clipboard_change_count_fn callback, void* user_data, ntk_release_fn release);
/** Reads every item and type of a pasteboard. scope may be NULL (the general pasteboard). */
ntk_clipboard_error NTK_CALL ntk_clipboard_read_async(const ntk_clipboard_scope* scope, ntk_clipboard_read_fn callback, void* user_data, ntk_release_fn release);
/** Reads the data of one type (required) from the first item that has it. scope may be NULL. */
ntk_clipboard_error NTK_CALL ntk_clipboard_read_data_async(const char* type, const ntk_clipboard_scope* scope, ntk_clipboard_bytes_fn callback, void* user_data, ntk_release_fn release);
/** Reads the types of the items, and which items have a type that conforms to one of matching_types (a type
    matches itself; public.text matches public.utf8-plain-text). NULL and 0 do not filter; a non-NULL array of
    0 types is INVALID_PARAMETER. */
ntk_clipboard_error NTK_CALL ntk_clipboard_get_snapshot_async(const char* const* matching_types, size_t matching_type_count, const ntk_clipboard_scope* scope, ntk_clipboard_snapshot_fn callback, void* user_data, ntk_release_fn release);
/** Clears a pasteboard. scope may be NULL (the general pasteboard). */
ntk_clipboard_error NTK_CALL ntk_clipboard_clear_async(const ntk_clipboard_scope* scope, ntk_clipboard_change_count_fn callback, void* user_data, ntk_release_fn release);
/** Creates a named or a unique pasteboard. request is required. */
ntk_clipboard_error NTK_CALL ntk_clipboard_create_pasteboard_async(const ntk_clipboard_create_request* request, ntk_clipboard_scope_fn callback, void* user_data, ntk_release_fn release);
/** Releases a named or unique pasteboard. scope is required; the general pasteboard is
    CANNOT_REMOVE_GENERAL. */
ntk_clipboard_error NTK_CALL ntk_clipboard_remove_pasteboard_async(const ntk_clipboard_scope* scope, ntk_clipboard_done_fn callback, void* user_data, ntk_release_fn release);
/** Detects which patterns the content has, without reading it. patterns is not 0. *out_request_id (may be
    NULL) is the ID ntk_clipboard_cancel_detection takes, written before the function returns. */
ntk_clipboard_error NTK_CALL ntk_clipboard_detect_patterns_async(ntk_clipboard_patterns patterns, const ntk_clipboard_scope* scope, ntk_clipboard_patterns_fn callback, void* user_data, ntk_release_fn release, uint64_t* out_request_id);
/** Detects the values of the patterns: this reads the content, and the system may ask the user. As
    ntk_clipboard_detect_patterns_async for patterns and out_request_id. */
ntk_clipboard_error NTK_CALL ntk_clipboard_detect_values_async(ntk_clipboard_patterns patterns, const ntk_clipboard_scope* scope, ntk_clipboard_values_fn callback, void* user_data, ntk_release_fn release, uint64_t* out_request_id);
/** Detects the metadata of the content, without reading it. As ntk_clipboard_detect_patterns_async for
    out_request_id. */
ntk_clipboard_error NTK_CALL ntk_clipboard_detect_metadata_async(const ntk_clipboard_scope* scope, ntk_clipboard_metadata_fn callback, void* user_data, ntk_release_fn release, uint64_t* out_request_id);
/** Reads how the system lets this app read the pasteboard of scope. scope may be NULL (the general
    pasteboard). */
ntk_clipboard_error NTK_CALL ntk_clipboard_get_access_behavior_async(const ntk_clipboard_scope* scope, ntk_clipboard_access_behavior_fn callback, void* user_data, ntk_release_fn release);
/** Compares the change count of the pasteboard with the last check (this function's, or a change listener's of
    the same scope); it does not look at the foreground. When neither has seen the scope yet, the result is 1.
    scope may be NULL. */
ntk_clipboard_error NTK_CALL ntk_clipboard_check_foreground_change_async(const ntk_clipboard_scope* scope, ntk_clipboard_bool_fn callback, void* user_data, ntk_release_fn release);
/** Cancels a detection of ntk_clipboard_detect_patterns_async, _detect_values_async or _detect_metadata_async by
    the ID written to out_request_id: its completion comes once with CANCELED. An unknown ID or one whose
    completion came is NONE and does nothing. */
ntk_clipboard_error NTK_CALL ntk_clipboard_cancel_detection(uint64_t request_id);
/** Starts watching a pasteboard. interval_seconds 0 is the default (0.5); a negative value, NaN or above 60
    is INVALID_PARAMETER. done is called once for an accepted registration, before the first event, with
    whether watching started; release comes after done on a failure, after the removal on a success.
    *out_listener stays valid until ntk_clipboard_listener_remove, which must be called once for every non-
    NULL *out_listener. */
ntk_clipboard_error NTK_CALL ntk_clipboard_add_change_listener_async(const ntk_clipboard_scope* scope, double interval_seconds, ntk_clipboard_change_fn callback, ntk_clipboard_done_fn done, void* user_data, ntk_release_fn release, ntk_clipboard_listener** out_listener);
/** Removes a change listener. NULL does nothing. Using a listener again after its removal, or removing a
    listener of another kind, is outside the contract. */
void                NTK_CALL ntk_clipboard_listener_remove(ntk_clipboard_listener* listener);

/** The change count of the pasteboard when it was read. */
int64_t        NTK_CALL ntk_clipboard_read_result_change_count(const ntk_clipboard_read_result* result);
/** The number of items. */
size_t         NTK_CALL ntk_clipboard_read_result_item_count(const ntk_clipboard_read_result* result);
/** The number of types of item; 0 for an index out of range. */
size_t         NTK_CALL ntk_clipboard_read_result_item_type_count(const ntk_clipboard_read_result* result, size_t item);
/** A type of item; NULL for an index out of range. Valid until the result is freed. U+0000 in a name the
    pasteboard holds is given as U+FFFD (as in all text the library gives out); when two names become the same,
    both are listed. */
const char*    NTK_CALL ntk_clipboard_read_result_item_type_at(const ntk_clipboard_read_result* result, size_t item, size_t index, size_t* out_size);
/** The data of type in item, *out_size its size; NULL when the item has no such type. Valid until the
    result is freed. type is a name as ntk_clipboard_read_result_item_type_at gives it, so every listed type
    finds its data. When two types are listed under the same name, the name finds the data of the type whose
    own name it is, or else of the first of them in the sorted order of the names the pasteboard holds. A type
    whose own name holds U+0000 cannot be read by name with ntk_clipboard_read_data_async (a C string cannot
    hold it). */
const uint8_t* NTK_CALL ntk_clipboard_read_result_data(const ntk_clipboard_read_result* result, size_t item, const char* type, size_t* out_size);
/** Releases the result. Does nothing for NULL. */
void           NTK_CALL ntk_clipboard_read_result_free(ntk_clipboard_read_result* result);
/** The change count of the pasteboard when it was read. */
int64_t        NTK_CALL ntk_clipboard_snapshot_change_count(const ntk_clipboard_snapshot* snapshot);
/** The number of items. */
size_t         NTK_CALL ntk_clipboard_snapshot_item_count(const ntk_clipboard_snapshot* snapshot);
/** The number of types of item; 0 for an index out of range. */
size_t         NTK_CALL ntk_clipboard_snapshot_item_type_count(const ntk_clipboard_snapshot* snapshot, size_t item);
/** A type of item; NULL for an index out of range. Valid until the snapshot is freed. U+0000 in a name is
    given as U+FFFD, as in ntk_clipboard_read_result_item_type_at. */
const char*    NTK_CALL ntk_clipboard_snapshot_item_type_at(const ntk_clipboard_snapshot* snapshot, size_t item, size_t index, size_t* out_size);
/** The number of items that have one of the matching types. */
size_t         NTK_CALL ntk_clipboard_snapshot_matching_count(const ntk_clipboard_snapshot* snapshot);
/** The index of a matching item; -1 for an index out of range. */
int64_t        NTK_CALL ntk_clipboard_snapshot_matching_at(const ntk_clipboard_snapshot* snapshot, size_t index);
/** Releases the snapshot. Does nothing for NULL. */
void           NTK_CALL ntk_clipboard_snapshot_free(ntk_clipboard_snapshot* snapshot);
/** The kind of the pasteboard that changed; -1 for NULL (0 is GENERAL). */
ntk_clipboard_scope_kind NTK_CALL ntk_clipboard_change_scope_kind(const ntk_clipboard_change* change);
/** The name of the pasteboard that changed; NULL for the general pasteboard. */
const char*    NTK_CALL ntk_clipboard_change_scope_name(const ntk_clipboard_change* change, size_t* out_size);
/** The change count after the change. */
int64_t        NTK_CALL ntk_clipboard_change_count(const ntk_clipboard_change* change);
/** Releases the change. Does nothing for NULL. */
void           NTK_CALL ntk_clipboard_change_free(ntk_clipboard_change* change);

#ifdef __cplusplus
}
#endif
#endif
