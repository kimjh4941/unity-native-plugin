/**
 * @file Notification.h
 * @brief Local notifications: the delegate, the permission, showing and scheduling, categories and events.
 *
 * Rules for the whole C ABI (C ABI design part 1, chapter 1): every function may be called from any
 * thread, except ntk_notification_install (main thread only), and none waits for the main thread;
 * completions, events and accepted releases arrive on the main thread; strings are NUL-terminated
 * UTF-8; this header is C99, includes only <stddef.h> and <stdint.h> (through Common.h), and is ASCII only. The
 * declarations are those of Appendix A of the C ABI design part 2 (macOS), which
 * scripts/check_c_abi_contract_mac.py compares with this file.
 */
#ifndef NATIVETOOLKITC_NOTIFICATION_H
#define NATIVETOOLKITC_NOTIFICATION_H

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
     same as a zero-filled one, except ntk_notification_trigger: NULL is IMMEDIATE, while a
     zero-filled trigger is a TIME_INTERVAL of 0 seconds and is INVALID_PARAMETER.
   - system_code is always 0 on macOS (ntk_last_system_code too).
   - Enumerations can grow: write a default branch.
   - Every function that can reach the notification center (all but the readers, the _free functions, the builder's
     setters and ntk_notification_listener_remove) returns NOT_SUPPORTED in a process without an app bundle, before
     any other check (a NULL callback among them). ntk_notification_install checks the thread first: off the main
     thread it is WRONG_THREAD. */

/** The error of a notification function or callback: one of NTK_NOTIFICATION_ERROR_*. The numbers are those
    of every OS (scripts/c_abi_error_numbers.json); macOS never returns some of them. */
typedef int32_t ntk_notification_error;
/** The values of ntk_notification_error. */
enum {
    NTK_NOTIFICATION_ERROR_NONE = 0,
    NTK_NOTIFICATION_ERROR_INVALID_PARAMETER = 1,
    NTK_NOTIFICATION_ERROR_NOT_INITIALIZED = 2,
    NTK_NOTIFICATION_ERROR_NOT_SUPPORTED = 3,
    NTK_NOTIFICATION_ERROR_UNKNOWN = 4,
    NTK_NOTIFICATION_ERROR_OUT_OF_MEMORY = 5,
    NTK_NOTIFICATION_ERROR_CANCELED = 6,
    NTK_NOTIFICATION_ERROR_CANCELED_BY_SYSTEM = 7,
    NTK_NOTIFICATION_ERROR_NOT_FOREGROUND = 8,
    NTK_NOTIFICATION_ERROR_HOST_START_FAILED = 9,
    NTK_NOTIFICATION_ERROR_PERMISSION_DENIED = 10,
    NTK_NOTIFICATION_ERROR_EXACT_ALARM_NOT_ALLOWED = 11,
    NTK_NOTIFICATION_ERROR_RESOURCE_NOT_FOUND = 12,
    NTK_NOTIFICATION_ERROR_STORAGE_FAILED = 13,
    NTK_NOTIFICATION_ERROR_SERVICE_START_NOT_ALLOWED = 14,
    NTK_NOTIFICATION_ERROR_SETTINGS_NOT_OPENED = 15,
    NTK_NOTIFICATION_ERROR_WRONG_THREAD = 16,
    NTK_NOTIFICATION_ERROR_ATTACHMENT_LOAD_FAILED = 17,
    NTK_NOTIFICATION_ERROR_ADD_REQUEST_FAILED = 18,
    NTK_NOTIFICATION_ERROR_SET_BADGE_COUNT_FAILED = 19,
    NTK_NOTIFICATION_ERROR_AUTHORIZATION_FAILED = 20
};

/** The notification permission of the app. */
typedef int32_t ntk_notification_authorization_status;
/** The values of ntk_notification_authorization_status. 4 and 5 are iOS's EPHEMERAL and UNKNOWN, which macOS
    does not have. */
enum {
    NTK_NOTIFICATION_STATUS_NOT_DETERMINED = 0,
    NTK_NOTIFICATION_STATUS_DENIED = 1,
    NTK_NOTIFICATION_STATUS_AUTHORIZED = 2,
    NTK_NOTIFICATION_STATUS_PROVISIONAL = 3,
    NTK_NOTIFICATION_STATUS_UNSUPPORTED = 6
};

/** What to ask permission for: bits of NTK_NOTIFICATION_PERMISSION_*. 0 is alert, sound and badge; an
    unknown bit is INVALID_PARAMETER. */
typedef uint32_t ntk_notification_permission_options;
/** The values of ntk_notification_permission_options. */
enum {
    NTK_NOTIFICATION_PERMISSION_ALERT = 1u << 0,
    NTK_NOTIFICATION_PERMISSION_SOUND = 1u << 1,
    NTK_NOTIFICATION_PERMISSION_BADGE = 1u << 2,
    NTK_NOTIFICATION_PERMISSION_PROVISIONAL = 1u << 3,
    NTK_NOTIFICATION_PERMISSION_PROVIDES_APP_SETTINGS = 1u << 4
};

/** When a notification is delivered. */
typedef int32_t ntk_notification_trigger_kind;
/** The values of ntk_notification_trigger_kind: those of iOS, and IMMEDIATE, which iOS does not have. 2 is
    iOS's LOCATION, which macOS does not have. */
enum {
    NTK_NOTIFICATION_TRIGGER_TIME_INTERVAL = 0,
    NTK_NOTIFICATION_TRIGGER_CALENDAR = 1,
    NTK_NOTIFICATION_TRIGGER_IMMEDIATE = 3
};

/** Which fields of a calendar trigger are set: bits of NTK_NOTIFICATION_CALENDAR_*. */
typedef uint32_t ntk_notification_calendar_fields;
/** The values of ntk_notification_calendar_fields. */
enum {
    NTK_NOTIFICATION_CALENDAR_YEAR = 1u << 0,
    NTK_NOTIFICATION_CALENDAR_MONTH = 1u << 1,
    NTK_NOTIFICATION_CALENDAR_DAY = 1u << 2,
    NTK_NOTIFICATION_CALENDAR_HOUR = 1u << 3,
    NTK_NOTIFICATION_CALENDAR_MINUTE = 1u << 4,
    NTK_NOTIFICATION_CALENDAR_SECOND = 1u << 5,
    NTK_NOTIFICATION_CALENDAR_WEEKDAY = 1u << 6
};

/** The content of a notification, built with ntk_notification_content_create and its setters. Owned by the
    caller: free it with ntk_notification_content_free. A function that takes it copies what it needs. */
typedef struct ntk_notification_content ntk_notification_content;
/** Scheduled or delivered notifications. Owned by the receiver: free it with ntk_notification_list_free. */
typedef struct ntk_notification_list ntk_notification_list;
/** A response to a notification. Owned by the receiver: free it with ntk_notification_interaction_free. */
typedef struct ntk_notification_interaction ntk_notification_interaction;
/** The user asked for the app's notification settings. Owned by the receiver: free it with
    ntk_notification_settings_request_free. */
typedef struct ntk_notification_settings_request ntk_notification_settings_request;
/** A notification listener, from its add function until ntk_notification_listener_remove. */
typedef struct ntk_notification_listener ntk_notification_listener;

#pragma pack(push, 8)
/** When to deliver: TIME_INTERVAL (seconds above 0, at least 1 without repeating and at least 60 when repeats
    is 1, finite), CALENDAR (calendar_fields not 0, each field set in range: month 1-12, day 1-31, hour 0-23,
    minute and second 0-59, weekday 1-7; the year has no range; a field whose bit is not set is not read) or
    IMMEDIATE, which ntk_notification_schedule_async refuses. A NULL trigger is IMMEDIATE. A zero-filled trigger
    is TIME_INTERVAL with 0 seconds, so INVALID_PARAMETER: set kind. Any other trigger is INVALID_PARAMETER. */
typedef struct ntk_notification_trigger {
    uint32_t struct_size;
    uint32_t reserved0;
    ntk_notification_trigger_kind kind;
    uint8_t repeats;
    uint8_t reserved1[3];
    double seconds;
    ntk_notification_calendar_fields calendar_fields;
    int32_t year;
    int32_t month;
    int32_t day;
    int32_t hour;
    int32_t minute;
    int32_t second;
    int32_t weekday;
} ntk_notification_trigger;

/** An action button of a category: id (not empty) and title are required; is_text_input 1 asks for text,
    with text_input_placeholder (NULL for none). A placeholder without is_text_input is INVALID_PARAMETER: it
    would be dropped. */
typedef struct ntk_notification_action {
    uint32_t struct_size;
    uint32_t reserved0;
    const char* id;
    const char* title;
    const char* text_input_placeholder;
    uint8_t is_foreground;
    uint8_t is_text_input;
    uint8_t reserved1[6];
} ntk_notification_action;

/** A category: id of 1 to 64 characters, and its actions (NULL when action_count is 0). */
typedef struct ntk_notification_category {
    uint32_t struct_size;
    uint32_t reserved0;
    const char* id;
    const ntk_notification_action* actions;
    size_t action_count;
} ntk_notification_category;
#pragma pack(pop)

/** Completes an operation with no value. */
typedef void (NTK_CALL *ntk_notification_done_fn)(void* user_data, ntk_notification_error error, uint32_t system_code);
/** Completes an operation with a yes or no: value is 1 for yes. A permission request the user declined is
    NONE with value 0. */
typedef void (NTK_CALL *ntk_notification_bool_fn)(void* user_data, ntk_notification_error error, uint32_t system_code, int32_t value);
/** Completes ntk_notification_get_authorization_status_async. */
typedef void (NTK_CALL *ntk_notification_status_fn)(void* user_data, ntk_notification_error error, uint32_t system_code, ntk_notification_authorization_status status);
/** Completes a listing. list is NULL unless error is NONE. */
typedef void (NTK_CALL *ntk_notification_list_fn)(void* user_data, ntk_notification_error error, uint32_t system_code, ntk_notification_list* list);
/** Completes ntk_notification_get_launch_response_async. interaction is the response that launched the app,
    NULL when none did. */
typedef void (NTK_CALL *ntk_notification_launch_fn)(void* user_data, ntk_notification_error error, uint32_t system_code, ntk_notification_interaction* interaction);
/** An event of an interaction listener: the body or an action of a notification of this library was chosen.
    Free interaction with ntk_notification_interaction_free. */
typedef void (NTK_CALL *ntk_notification_interaction_fn)(void* user_data, ntk_notification_interaction* interaction);
/** An event of a settings request listener. Free request with ntk_notification_settings_request_free. */
typedef void (NTK_CALL *ntk_notification_settings_request_fn)(void* user_data, ntk_notification_settings_request* request);

/** Installs the library's notification delegate in front of the current one, which keeps getting the
    notifications the library did not make. Main thread only (another thread is WRONG_THREAD); synchronous;
    idempotent; works before NSApp exists. Call it in main or by applicationWillFinishLaunching so that a
    cold-start response is the launch response. NONE when installed, already installed or installed again;
    NOT_SUPPORTED in a process without an app bundle. */
ntk_notification_error NTK_CALL ntk_notification_install(void);
/** Asks the user for the notification permission. */
ntk_notification_error NTK_CALL ntk_notification_request_permission_async(ntk_notification_permission_options options, ntk_notification_bool_fn callback, void* user_data, ntk_release_fn release);
/** Reads the notification permission. A failed completion's status is NOT_DETERMINED (0); a status this version
    does not know is UNSUPPORTED. */
ntk_notification_error NTK_CALL ntk_notification_get_authorization_status_async(ntk_notification_status_fn callback, void* user_data, ntk_release_fn release);
/** Tells whether notifications are allowed. */
ntk_notification_error NTK_CALL ntk_notification_has_permission_async(ntk_notification_bool_fn callback, void* user_data, ntk_release_fn release);
/** Opens the notification settings of the app. */
ntk_notification_error NTK_CALL ntk_notification_open_settings_async(ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Delivers a notification. content is required; trigger may be NULL (IMMEDIATE; a zero-filled trigger is
    INVALID_PARAMETER). Without the permission (authorized or provisional) the completion is PERMISSION_DENIED
    and nothing is added. */
ntk_notification_error NTK_CALL ntk_notification_show_async(const ntk_notification_content* content, const ntk_notification_trigger* trigger, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Replaces the notification of identifier with content, or adds it: identifier is its identifier, and the id
    of content is not used. A NULL or "" identifier is INVALID_PARAMETER; one that is not 1 to 128 characters of
    A-Z, a-z, 0-9, - and _ completes with INVALID_PARAMETER when the permission is given. trigger is as for
    ntk_notification_show_async (NULL is IMMEDIATE). Without the permission (authorized or provisional) the
    completion is PERMISSION_DENIED and nothing is replaced. */
ntk_notification_error NTK_CALL ntk_notification_update_async(const char* identifier, const ntk_notification_content* content, const ntk_notification_trigger* trigger, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Schedules a notification. trigger must be TIME_INTERVAL or CALENDAR (IMMEDIATE, NULL and zero-filled are
    INVALID_PARAMETER). Without the permission the completion is PERMISSION_DENIED, as for show. */
ntk_notification_error NTK_CALL ntk_notification_schedule_async(const ntk_notification_content* content, const ntk_notification_trigger* trigger, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Cancels a scheduled notification. The completion comes after the system's removal call returned (the
    order of the calls, not the system's view). A NULL identifier is INVALID_PARAMETER; "" removes nothing and
    completes with NONE. */
ntk_notification_error NTK_CALL ntk_notification_cancel_scheduled_async(const char* identifier, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Cancels every scheduled notification. As ntk_notification_cancel_scheduled_async for the completion. */
ntk_notification_error NTK_CALL ntk_notification_cancel_all_scheduled_async(ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Lists the scheduled notifications. */
ntk_notification_error NTK_CALL ntk_notification_get_scheduled_async(ntk_notification_list_fn callback, void* user_data, ntk_release_fn release);
/** Lists the delivered notifications. */
ntk_notification_error NTK_CALL ntk_notification_get_delivered_async(ntk_notification_list_fn callback, void* user_data, ntk_release_fn release);
/** Removes a delivered notification. As ntk_notification_cancel_scheduled_async for the completion and the
    identifier. */
ntk_notification_error NTK_CALL ntk_notification_remove_delivered_async(const char* identifier, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Removes every delivered notification. As ntk_notification_cancel_scheduled_async for the completion. */
ntk_notification_error NTK_CALL ntk_notification_remove_all_delivered_async(ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Registers a category, replacing one with the same id; the others stay. The completion comes after the
    categories were read back: STORAGE_FAILED when the change was not seen there (it may still be applied). */
ntk_notification_error NTK_CALL ntk_notification_register_category_async(const ntk_notification_category* category, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Removes a category; the others stay. identifier is a category id of up to 64 characters (above 64 is
    INVALID_PARAMETER: a limit of macOS); "" removes nothing and completes with NONE. STORAGE_FAILED as for
    ntk_notification_register_category_async. */
ntk_notification_error NTK_CALL ntk_notification_remove_category_async(const char* identifier, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Sets the badge of the app's icon; 0 removes it, a negative count is INVALID_PARAMETER. */
ntk_notification_error NTK_CALL ntk_notification_set_badge_count_async(int32_t count, ntk_notification_done_fn callback, void* user_data, ntk_release_fn release);
/** Gets the response that launched the app. NOT_INITIALIZED before the delegate was installed. */
ntk_notification_error NTK_CALL ntk_notification_get_launch_response_async(ntk_notification_launch_fn callback, void* user_data, ntk_release_fn release);
/** Adds an interaction listener. NOT_INITIALIZED before the delegate was installed (from C or Swift), after the
    checks of the callback and the output.
    Responses that come while no listener of this kind is active are kept and given to the next one, within these
    limits. Before the first listener of either kind is added, the library's event hub keeps them: the last 32
    events of both kinds together, none while a Swift handler is in MacNotificationManager.shared.events (it gets
    them), and a Swift handler added first takes the kept ones. From the first listener of either kind on, the
    last 32 of this kind are kept.
    *out_listener stays valid until ntk_notification_listener_remove. */
ntk_notification_error NTK_CALL ntk_notification_add_interaction_listener(ntk_notification_interaction_fn callback, void* user_data, ntk_release_fn release, ntk_notification_listener** out_listener);
/** Adds a settings request listener. As ntk_notification_add_interaction_listener. */
ntk_notification_error NTK_CALL ntk_notification_add_settings_request_listener(ntk_notification_settings_request_fn callback, void* user_data, ntk_release_fn release, ntk_notification_listener** out_listener);
/** Removes a notification listener. NULL does nothing. Using a listener again after its removal, or
    removing a listener of another kind, is outside the contract. */
void                   NTK_CALL ntk_notification_listener_remove(ntk_notification_listener* listener);

/** Creates a content with id and title. Limits of macOS (iOS has none of them but the empty id): an empty id or
    title is INVALID_PARAMETER here; an id that is not 1 to 128 characters of A-Z, a-z, 0-9, - and _, a title above
    128 characters and a body above 1024 characters complete show and schedule with INVALID_PARAMETER (the
    library's checks; without the permission the completion is PERMISSION_DENIED first). update does the same
    for the title and the body, and checks its identifier instead of the id. */
ntk_notification_error NTK_CALL ntk_notification_content_create(const char* id, const char* title, ntk_notification_content** out_content);
/** Sets the body; NULL removes it. Above 1024 characters completes show, update and schedule with
    INVALID_PARAMETER when the permission is given (a limit of macOS). */
ntk_notification_error NTK_CALL ntk_notification_content_set_body(ntk_notification_content* content, const char* body);
/** Sets the subtitle; NULL removes it. */
ntk_notification_error NTK_CALL ntk_notification_content_set_subtitle(ntk_notification_content* content, const char* subtitle);
/** Sets the category; NULL and "" remove it. An id above 64 characters is INVALID_PARAMETER (a limit of macOS: the
    library's limit for category ids). */
ntk_notification_error NTK_CALL ntk_notification_content_set_category(ntk_notification_content* content, const char* category_id);
/** Adds a userInfo entry, replacing one with the same key. An empty key and a key the library uses are
    INVALID_PARAMETER. */
ntk_notification_error NTK_CALL ntk_notification_content_add_user_info(ntk_notification_content* content, const char* key, const char* value);
/** Sets the badge the notification gives the app's icon: 0 or more; -1 means not set (the badge does not change, as
    without a call). Below -1 is INVALID_PARAMETER. */
ntk_notification_error NTK_CALL ntk_notification_content_set_badge(ntk_notification_content* content, int32_t badge);
/** Releases the content. Does nothing for NULL. */
void                   NTK_CALL ntk_notification_content_free(ntk_notification_content* content);

/** The number of notifications. */
size_t      NTK_CALL ntk_notification_list_count(const ntk_notification_list* list);
/** The identifier of a notification; NULL for an index out of range. */
const char* NTK_CALL ntk_notification_list_identifier_at(const ntk_notification_list* list, size_t index, size_t* out_size);
/** The title of a notification; NULL for an index out of range. */
const char* NTK_CALL ntk_notification_list_title_at(const ntk_notification_list* list, size_t index, size_t* out_size);
/** The body of a notification; NULL for none or an index out of range. */
const char* NTK_CALL ntk_notification_list_body_at(const ntk_notification_list* list, size_t index, size_t* out_size);
/** When a delivered notification was delivered, in milliseconds since 1970 (negative before 1970); 0 for a
    scheduled one, an index out of range, NULL and a date beyond int64_t. */
int64_t     NTK_CALL ntk_notification_list_date_millis_at(const ntk_notification_list* list, size_t index);
/** Releases the list. Does nothing for NULL. */
void        NTK_CALL ntk_notification_list_free(ntk_notification_list* list);
/** The identifier of the notification. */
const char* NTK_CALL ntk_notification_interaction_notification_id(const ntk_notification_interaction* interaction, size_t* out_size);
/** The action chosen: an action's id, or com.apple.UNNotificationDefaultActionIdentifier for the body. */
const char* NTK_CALL ntk_notification_interaction_action_id(const ntk_notification_interaction* interaction, size_t* out_size);
/** The text the user entered; NULL unless the action asks for text. */
const char* NTK_CALL ntk_notification_interaction_user_text(const ntk_notification_interaction* interaction, size_t* out_size);
/** The notification's userInfo as a JSON object, without the library's own key. On macOS every value is a string:
    the library writes string values only (ntk_notification_content_add_user_info). */
const char* NTK_CALL ntk_notification_interaction_user_info_json(const ntk_notification_interaction* interaction, size_t* out_size);
/** 1 when this response launched the app; 0 when it did not, and for NULL. */
int32_t     NTK_CALL ntk_notification_interaction_is_launch(const ntk_notification_interaction* interaction);
/** Releases the response. Does nothing for NULL. */
void        NTK_CALL ntk_notification_interaction_free(ntk_notification_interaction* interaction);
/** The identifier of the notification the request came from; NULL when it came from the settings. */
const char* NTK_CALL ntk_notification_settings_request_notification_id(const ntk_notification_settings_request* request, size_t* out_size);
/** Releases the request. Does nothing for NULL. */
void        NTK_CALL ntk_notification_settings_request_free(ntk_notification_settings_request* request);

#ifdef __cplusplus
}
#endif
#endif
