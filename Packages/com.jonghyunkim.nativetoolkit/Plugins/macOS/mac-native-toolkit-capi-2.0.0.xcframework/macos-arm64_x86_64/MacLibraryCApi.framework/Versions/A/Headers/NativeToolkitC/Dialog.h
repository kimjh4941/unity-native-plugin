/**
 * @file Dialog.h
 * @brief Alerts and the open and save panels, with cancellation.
 *
 * Rules for the whole C ABI (C ABI design part 1, chapter 1): every function may be called from any
 * thread, except ntk_notification_install (main thread only), and none waits for the main thread;
 * completions, events and accepted releases arrive on the main thread; strings are NUL-terminated
 * UTF-8; this header is C99, includes only <stddef.h> and <stdint.h> (through Common.h), and is ASCII only. The
 * declarations are those of Appendix A of the C ABI design part 2 (macOS), which
 * scripts/check_c_abi_contract_mac.py compares with this file.
 */
#ifndef NATIVETOOLKITC_DIALOG_H
#define NATIVETOOLKITC_DIALOG_H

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
     same as a zero-filled one, except ntk_dialog_icon: NULL is no icon, while a zero-filled icon
     has kind 0 and is INVALID_PARAMETER.
   - system_code is always 0 on macOS (ntk_last_system_code too).
   - Enumerations can grow: write a default branch. */

/** The error of a dialog function or callback: one of NTK_DIALOG_ERROR_*. The numbers are those of every OS
    (scripts/c_abi_error_numbers.json). */
typedef int32_t ntk_dialog_error;
/** The values of ntk_dialog_error. */
enum {
    NTK_DIALOG_ERROR_NONE = 0,
    NTK_DIALOG_ERROR_INVALID_PARAMETER = 1,
    NTK_DIALOG_ERROR_NOT_INITIALIZED = 2,
    NTK_DIALOG_ERROR_NOT_SUPPORTED = 3,
    NTK_DIALOG_ERROR_UNKNOWN = 4,
    NTK_DIALOG_ERROR_OUT_OF_MEMORY = 5,
    NTK_DIALOG_ERROR_CANCELED = 6,
    NTK_DIALOG_ERROR_CANCELED_BY_SYSTEM = 7,
    NTK_DIALOG_ERROR_NOT_FOREGROUND = 8,
    NTK_DIALOG_ERROR_HOST_START_FAILED = 9,
    NTK_DIALOG_ERROR_SHOW_FAILED = 10
};

/** The style of an alert. */
typedef int32_t ntk_dialog_style;
/** The values of ntk_dialog_style. */
enum {
    NTK_DIALOG_STYLE_INFORMATIONAL = 0,
    NTK_DIALOG_STYLE_WARNING = 1,
    NTK_DIALOG_STYLE_CRITICAL = 2
};

/** Where the icon of an alert comes from. */
typedef int32_t ntk_dialog_icon_kind;
/** The values of ntk_dialog_icon_kind. */
enum {
    NTK_DIALOG_ICON_SYSTEM_SYMBOL = 1,
    NTK_DIALOG_ICON_FILE_PATH = 2,
    NTK_DIALOG_ICON_NAMED_IMAGE = 3,
    NTK_DIALOG_ICON_APP_ICON = 4,
    NTK_DIALOG_ICON_SYSTEM_IMAGE = 5
};

/** How a symbol icon is drawn. A SYSTEM_SYMBOL icon needs one: with DEFAULT (0) the alert completes with
    INVALID_PARAMETER. PALETTE needs 1 to 3 colors. */
typedef int32_t ntk_dialog_icon_rendering;
/** The values of ntk_dialog_icon_rendering. */
enum {
    NTK_DIALOG_ICON_RENDERING_DEFAULT = 0,
    NTK_DIALOG_ICON_RENDERING_MONOCHROME = 1,
    NTK_DIALOG_ICON_RENDERING_HIERARCHICAL = 2,
    NTK_DIALOG_ICON_RENDERING_PALETTE = 3,
    NTK_DIALOG_ICON_RENDERING_MULTICOLOR = 4
};

/** The weight of a symbol icon; 0 is the default. */
typedef int32_t ntk_dialog_icon_weight;
/** The values of ntk_dialog_icon_weight. */
enum {
    NTK_DIALOG_ICON_WEIGHT_DEFAULT = 0,
    NTK_DIALOG_ICON_WEIGHT_ULTRALIGHT = 1,
    NTK_DIALOG_ICON_WEIGHT_THIN = 2,
    NTK_DIALOG_ICON_WEIGHT_LIGHT = 3,
    NTK_DIALOG_ICON_WEIGHT_REGULAR = 4,
    NTK_DIALOG_ICON_WEIGHT_MEDIUM = 5,
    NTK_DIALOG_ICON_WEIGHT_SEMIBOLD = 6,
    NTK_DIALOG_ICON_WEIGHT_BOLD = 7,
    NTK_DIALOG_ICON_WEIGHT_HEAVY = 8,
    NTK_DIALOG_ICON_WEIGHT_BLACK = 9
};

/** The scale of a symbol icon; 0 is the default. */
typedef int32_t ntk_dialog_icon_scale;
/** The values of ntk_dialog_icon_scale. */
enum {
    NTK_DIALOG_ICON_SCALE_DEFAULT = 0,
    NTK_DIALOG_ICON_SCALE_SMALL = 1,
    NTK_DIALOG_ICON_SCALE_MEDIUM = 2,
    NTK_DIALOG_ICON_SCALE_LARGE = 3
};

/** What an open panel chooses: files or directories. */
typedef int32_t ntk_dialog_choose;
/** The values of ntk_dialog_choose. */
enum {
    NTK_DIALOG_CHOOSE_FILES = 0,
    NTK_DIALOG_CHOOSE_DIRECTORIES = 1
};

/** What a dialog result holds: a button, the paths of an open panel or the path of a save panel. */
typedef int32_t ntk_dialog_answer_kind;
/** The values of ntk_dialog_answer_kind. 1 is Android's DISMISSED, which macOS does not have. */
enum {
    NTK_DIALOG_ANSWER_BUTTON = 0,
    NTK_DIALOG_ANSWER_OPEN_PANEL = 2,
    NTK_DIALOG_ANSWER_SAVE_PANEL = 3
};

/** The result of a dialog. Owned by the receiver: free it with ntk_dialog_result_free. */
typedef struct ntk_dialog_result ntk_dialog_result;

#pragma pack(push, 8)
/** A button of an alert. title is required; key_equivalent NULL is none; is_default 1 makes it the default
    button. */
typedef struct ntk_dialog_alert_button {
    uint32_t struct_size;
    uint32_t reserved0;
    const char* title;
    const char* key_equivalent;
    uint8_t is_default;
    uint8_t reserved1[7];
} ntk_dialog_alert_button;

/** The icon of an alert: kind (not 0) and value (a symbol name, a file path, an image name), and for a
    symbol its rendering mode (required, see ntk_dialog_icon_rendering), colors (strings such as
    `#RRGGBB`), point size, weight and scale (0 for each of the last three is the default). */
typedef struct ntk_dialog_icon {
    uint32_t struct_size;
    uint32_t reserved0;
    ntk_dialog_icon_kind kind;
    ntk_dialog_icon_rendering rendering_mode;
    const char* value;
    const char* const* colors;
    size_t color_count;
    double point_size;
    ntk_dialog_icon_weight weight;
    ntk_dialog_icon_scale scale;
} ntk_dialog_icon;

/** An alert: title, message, style, buttons (at least one), icon (NULL for none), and a suppression
    checkbox when show_suppression is 1 (suppression_title NULL is the system's title).
    Rejected at the entry with INVALID_PARAMETER (no completion): no button, a button without a title,
    a style or an icon value out of range (an icon kind of 0 included), a point_size that is negative
    or not finite, and a suppression_title while show_suppression is 0 (it would be dropped).
    A NULL title is passed as empty: an empty title, more than one default button and an icon that
    does not hold together complete with INVALID_PARAMETER. */
typedef struct ntk_dialog_alert_request {
    uint32_t struct_size;
    uint32_t reserved0;
    const char* title;
    const char* message;     /**< NULL: none. */
    ntk_dialog_style style;
    uint8_t show_suppression;
    uint8_t reserved1[3];
    const ntk_dialog_alert_button* buttons;
    size_t button_count;
    const ntk_dialog_icon* icon;
    const char* suppression_title;
} ntk_dialog_alert_request;

/** An open panel: choose files or directories, one or several, allowed_types filename extensions (NULL and
    0 do not filter), directory (NULL is the default; "" is INVALID_PARAMETER at the entry). With a title,
    the other fields zero-filled choose one file. A NULL title is passed as empty, and an empty title
    completes with INVALID_PARAMETER (so a fully zero-filled request does too). */
typedef struct ntk_dialog_open_panel_request {
    uint32_t struct_size;
    uint32_t reserved0;
    const char* title;
    const char* message;     /**< NULL: none. */
    ntk_dialog_choose choose;
    uint8_t allows_multiple;
    uint8_t reserved1[3];
    const char* const* allowed_types;
    size_t allowed_type_count;
    const char* directory;
} ntk_dialog_open_panel_request;

/** A save panel: name_field the proposed name, allowed_types filename extensions (NULL and 0 do not
    filter), directory (NULL is the default; "" is INVALID_PARAMETER at the entry). A NULL title is passed
    as empty, and an empty title completes with INVALID_PARAMETER. */
typedef struct ntk_dialog_save_panel_request {
    uint32_t struct_size;
    uint32_t reserved0;
    const char* title;
    const char* message;     /**< NULL: none. */
    const char* name_field;
    const char* const* allowed_types;
    size_t allowed_type_count;
    const char* directory;
} ntk_dialog_save_panel_request;
#pragma pack(pop)

/** Completes a dialog. request_id is the one written to out_request_id. result is NULL unless error is
    NONE. Closing a panel without choosing is NONE with no path. CANCELED after ntk_dialog_cancel (delivered
    from a block of the main run loop, also under a modal of the host); CANCELED_BY_SYSTEM when the host
    stopped the modal. */
typedef void (NTK_CALL *ntk_dialog_result_fn)(void* user_data, uint64_t request_id, ntk_dialog_error error, uint32_t system_code, ntk_dialog_result* result);
/** The help button of an alert was pressed. Can come zero or more times before the completion of the same
    request. */
typedef void (NTK_CALL *ntk_dialog_help_fn)(void* user_data, uint64_t request_id);

/** Shows an alert, after the dialogs before it. help may be NULL (no help button). *out_request_id (may be
    NULL) is the ID ntk_dialog_cancel takes, written before the function returns. */
ntk_dialog_error NTK_CALL ntk_dialog_show_alert_async(const ntk_dialog_alert_request* request, ntk_dialog_help_fn help, ntk_dialog_result_fn callback, void* user_data, ntk_release_fn release, uint64_t* out_request_id);
/** Shows an open panel. As ntk_dialog_show_alert_async for out_request_id. */
ntk_dialog_error NTK_CALL ntk_dialog_show_open_panel_async(const ntk_dialog_open_panel_request* request, ntk_dialog_result_fn callback, void* user_data, ntk_release_fn release, uint64_t* out_request_id);
/** Shows a save panel. As ntk_dialog_show_alert_async for out_request_id. */
ntk_dialog_error NTK_CALL ntk_dialog_show_save_panel_async(const ntk_dialog_save_panel_request* request, ntk_dialog_result_fn callback, void* user_data, ntk_release_fn release, uint64_t* out_request_id);
/** Cancels a dialog that is waiting or shown: its completion comes once with CANCELED. Any thread. An
    unknown ID or one whose completion came is NONE and does nothing. */
ntk_dialog_error NTK_CALL ntk_dialog_cancel(uint64_t request_id);

/** What the result holds; -1 for NULL (0 is BUTTON). */
ntk_dialog_answer_kind NTK_CALL ntk_dialog_result_answer_kind(const ntk_dialog_result* result);
/** The index of the button pressed, from 0 in the order of the request's buttons; -1 when the result is not of
    a button, and for NULL. */
int32_t     NTK_CALL ntk_dialog_result_button_index(const ntk_dialog_result* result);
/** The title of the button pressed; NULL when the result is not of a button. */
const char* NTK_CALL ntk_dialog_result_button_title(const ntk_dialog_result* result, size_t* out_size);
/** 1 when the suppression checkbox was checked; 0 when it was not, when the result is not of a button, and for
    NULL. */
int32_t     NTK_CALL ntk_dialog_result_suppression_checked(const ntk_dialog_result* result);
/** The number of paths an open panel chose; 0 when it was closed without choosing, when the result is of
    another kind, and for NULL. */
size_t      NTK_CALL ntk_dialog_result_path_count(const ntk_dialog_result* result);
/** A path an open panel chose; NULL for an index out of range. The app can read and write it while the
    process lives, sandboxed or not. */
const char* NTK_CALL ntk_dialog_result_path_at(const ntk_dialog_result* result, size_t index, size_t* out_size);
/** For an open panel, the directory the panel showed when the user chose; for a save panel, the directory
    of the chosen path. "" (not NULL) when a panel was closed without choosing; NULL when the result is of a
    button, and for NULL. */
const char* NTK_CALL ntk_dialog_result_directory(const ntk_dialog_result* result, size_t* out_size);
/** The path a save panel chose; NULL when it was closed without choosing or the result is of another kind. */
const char* NTK_CALL ntk_dialog_result_save_path(const ntk_dialog_result* result, size_t* out_size);
/** Releases the result. Does nothing for NULL. */
void        NTK_CALL ntk_dialog_result_free(ntk_dialog_result* result);

#ifdef __cplusplus
}
#endif
#endif
