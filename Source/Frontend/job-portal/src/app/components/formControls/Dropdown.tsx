import React, { useEffect, useId, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { Controller } from "react-hook-form";
import type { Control, FieldValues, Path, RegisterOptions } from "react-hook-form";
import { cn } from "@app/utilities/cn";
import { computeFixedPortalPlacement } from "@designSystem/layouts/utilities/fixedPortalPlacement";
import {
  themeFieldBaseClass,
  themeFieldShellClass,
  themeFieldBorderErrorClass,
  themeFieldDisabledClass,
  themeFieldDisabledIconClass,
  themeFieldWrapperClass,
  themeFormControlMenuClass,
  themeFormControlMenuSearchInputClass,
  themeFormControlMenuSearchShellClass,
  themeFormDropdownOptionHoverClass,
  themeFormDropdownOptionSelectedClass,
  themeSelectTriggerActionsClass,
  themeSelectTriggerShellClass,
  themeSelectTriggerValueClass,
  themeControlChevronClass,
  themeControlIconClass,
  themeControlClearIconClass,
  themeControlClearButtonClass,
  resolveFormControlPortalLayerClass,
  themeFormControlTextClass,
  themeFormDropdownOptionClass,
  themeFormDropdownOptionDisabledClass,
  themeFormDropdownGroupOptionsClass,
  themeFormControlPlaceholderClass,
} from "@designSystem/theme/styles/componentStyle";
import { useLatest } from "@app/hooks/useLatest";
import { FormFieldLabel } from "./FormFieldLabel";
import { FormFieldFeedback } from "./FormFieldFeedback";
import type {
  FormFieldInfoTooltipProp,
  SelectClearableProp,
} from "./formControlFieldProps";
import {
  DEFAULT_SELECT_CLEARABLE,
  hasDropdownValue,
  resolvePickerClearable,
} from "./formControlDefaults";
import { AppIcon } from "@app/components/icons";
import { FormDropdownGroupHeading } from "./FormDropdownGroupHeading";
import {
  areOptionIdsEqual,
  createGroupHeadingId,
  createGroupedOptionRenderKey,
  filterFlatOptions,
  filterGroupedOptions,
  findNormalizedOptionLabel,
  flattenNormalizedOptions,
  isGroupedOptionsArray,
  isOptionDisabled,
  normalizeSearchText,
  normalizeSelectOptions,
  serializeOptionIdForForm,
  toOptionIdentityKey,
  type NormalizedOptionGroup,
  type NormalizedSelectOption,
  type SelectOption,
  type SelectOptionGroup,
} from "./dropdownGroupedOptions";

export type DropdownOption = SelectOption;

export type DropdownOptionGroup = SelectOptionGroup;

export type DropdownOptions = SelectOption[] | SelectOptionGroup[];

const FOCUSABLE_SELECTOR =
  'a[href], area[href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), button:not([disabled]), iframe, object, embed, [tabindex]:not([tabindex="-1"]), [contenteditable]';

const getDocumentFocusableElements = (): HTMLElement[] => {
  if (typeof document === "undefined") {
    return [];
  }

  const elements = Array.from(
    document.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR),
  );

  return elements
    .filter((el) => {
      const style = window.getComputedStyle(el);
      const isHidden =
        el.getAttribute("aria-hidden") === "true" ||
        style.display === "none" ||
        style.visibility === "hidden" ||
        el.offsetParent === null;
      const isHiddenInput =
        el.tagName === "INPUT" &&
        (el as HTMLInputElement).type === "hidden";

      return !isHidden && !isHiddenInput && el.tabIndex >= 0;
    })
    .sort((a, b) => {
      const tabIndexA = a.tabIndex > 0 ? a.tabIndex : Number.POSITIVE_INFINITY;
      const tabIndexB = b.tabIndex > 0 ? b.tabIndex : Number.POSITIVE_INFINITY;
      if (tabIndexA !== tabIndexB) {
        return tabIndexA - tabIndexB;
      }
      return a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING
        ? -1
        : 1;
    });
};

const moveFocusFromTrigger = (
  trigger: HTMLElement,
  shiftKey: boolean,
) => {
  const focusable = getDocumentFocusableElements();
  const currentIndex = focusable.indexOf(trigger);
  if (currentIndex === -1) {
    return;
  }

  const nextIndex = shiftKey ? currentIndex - 1 : currentIndex + 1;
  focusable[nextIndex]?.focus();
};

interface BaseDropdownProps
  extends FormFieldInfoTooltipProp, SelectClearableProp {
  label: string;
  options: DropdownOptions;
  /** When true, `options` is interpreted as grouped sections. */
  isGrouped?: boolean;
  placeholder?: string;
  helperText?: string;
  error?: string;
  disabled?: boolean;
  searchable?: boolean;
  /** The search text changed. When given, the options are the caller's answer to it (a server-side list) and are not filtered here. */
  onSearchChange?: (text: string) => void;
  /** Show required asterisk in label (validation still handled by rules) */
  required?: boolean;
  /** Show “(optional)” suffix when the field is not required */
  optional?: boolean;
  className?: string;
  /** A 32 px trigger with 14 px text, for a select inside a table row (enabled or disabled). */
  compact?: boolean;
  /** Controlled value (when not using react-hook-form) */
  value?: string | number;
  /** Default value for uncontrolled mode */
  defaultValue?: string;
  /** Change handler for uncontrolled/controlled usage outside of react-hook-form */
  onValueChange?: (value: string | undefined) => void;
  /** Visually hide the label (keeps it accessible via sr-only). Useful inside table cells. */
  hideLabel?: boolean;
  /** Optional action on the right of the label row (e.g. view-files icon). */
  labelAction?: React.ReactNode;
  /**
   * Extra control inline after the label / info icon (e.g. map view icon).
   */
  labelAddon?: React.ReactNode;
  /**
   * Optional action button / addon placed directly to the right of the select input control.
   */
  actionButton?: React.ReactNode;
  tabIndex?: number;
  /**
   * When true (default), auto-selects the only remaining option.
   * Disable in multi-row tables where a new blank row should stay empty.
   */
  autoSelectSingleOption?: boolean;
  /** Placeholder of the search box in the open menu. */
  searchPlaceholder?: string;
  /** Inline creation (optional, off by default): shows an "Add New" action at the foot of the menu. It also needs `canCreate` and `onCreate`, and the field enabled. */
  allowCreate?: boolean;
  /** Whether the user may create a record (the caller's permission check). */
  canCreate?: boolean;
  /** Name of the record in the create action: "Add New {createLabel}" and the text of the empty state. */
  createLabel?: string;
  /** Called when the user chooses the create action, with the text typed in the search box. The caller creates the record (a quick create or a dialog) and selects it afterwards. */
  onCreate?: (searchText: string) => void;
  /** When true, the contextual `Add "text"` action stays even if an option has exactly that label (default: it is hidden, so the existing record is chosen). */
  createOnExactMatch?: boolean;
  /** The options are being fetched: the menu shows "Loading..." instead of the empty state and the create action is hidden. */
  loading?: boolean;
  /** The text of a failed options fetch (the caller's message): the menu shows it instead of the empty state and the create action is hidden. */
  loadError?: string;
}

export interface DropdownProps<
  TFieldValues extends FieldValues = FieldValues,
> extends BaseDropdownProps {
  /** react-hook-form control object for controlled forms */
  control?: Control<TFieldValues>;
  /** Field name for react-hook-form (required when control is provided) */
  name?: string;
  /** Validation rules for react-hook-form */
  rules?: RegisterOptions<TFieldValues>;
}

const DropdownInner = <TFieldValues extends FieldValues = FieldValues>({
  label,
  options,
  isGrouped = false,
  placeholder = "Select an option",
  helperText,
  error,
  disabled,
  searchable = true,
  onSearchChange,
  clearable = DEFAULT_SELECT_CLEARABLE,
  showClearButton,
  hideClearButton,
  required,
  optional,
  className,
  compact,
  value,
  defaultValue,
  onValueChange,
  hideLabel = false,
  labelAction,
  labelAddon,
  actionButton,
  infoTooltip,
  control,
  name,
  autoSelectSingleOption = true,
  rules,
  tabIndex,
  searchPlaceholder = "Search...",
  allowCreate = false,
  canCreate = false,
  createLabel,
  onCreate,
  createOnExactMatch = false,
  loading = false,
  loadError,
}: DropdownProps<TFieldValues>) => {
  const generatedId = useId();
  const fieldId = name ?? `dropdown-${generatedId}`;
  const labelId = `${fieldId}-label`;
  const helperId = `${fieldId}-helper`;
  const errorId = `${fieldId}-error`;
  const [isOpen, setIsOpen] = useState(false);
  const [search, setSearchText] = useState("");
  const setSearch = (text: string) => {
    setSearchText(text);
    onSearchChange?.(text);
  };
  const [activeIndex, setActiveIndex] = useState(-1);
  const justOpenedRef = useRef(false);
  const [internalValue, setInternalValue] = useState<string | undefined>(
    defaultValue,
  );
  const containerRef = useRef<HTMLDivElement | null>(null);
  const menuRef = useRef<HTMLDivElement | null>(null);
  const triggerRef = useRef<HTMLDivElement | null>(null);
  const searchInputRef = useRef<HTMLInputElement | null>(null);
  const optionRefs = useRef<(HTMLButtonElement | null)[]>([]);
  const fieldContextRef = useRef<{
    currentValue?: string | number;
    fieldOnChange?: (value: string) => void;
  }>({});
  const listboxId = `${fieldId}-listbox`;
  const [menuStyle, setMenuStyle] = useState<{
    top: number;
    left: number;
    width: number;
    placement: "top" | "bottom";
    maxHeight: number;
  }>({ top: 0, left: 0, width: 0, placement: "bottom", maxHeight: 240 });

  const selectedValue = value ?? internalValue;

  const groupedMode = isGroupedOptionsArray(options ?? [], isGrouped);

  const normalizedOptions = useMemo<
    NormalizedSelectOption[] | NormalizedOptionGroup[]
  >(() => normalizeSelectOptions(options ?? [], groupedMode), [groupedMode, options]);

  const filteredOptions = useMemo(() => {
    if (onSearchChange) {
      return normalizedOptions;
    }
    if (groupedMode) {
      return filterGroupedOptions(
        normalizedOptions as NormalizedOptionGroup[],
        search,
      );
    }

    return filterFlatOptions(
      normalizedOptions as NormalizedSelectOption[],
      search,
    );
  }, [groupedMode, normalizedOptions, search, onSearchChange]);

  const selectableOptions = useMemo(() => {
    if (groupedMode) {
      return (filteredOptions as NormalizedOptionGroup[]).flatMap((group) =>
        group.options
          .filter((option) => !isOptionDisabled(option, group.disabled))
          .map((option) => ({ ...option, groupDisabled: group.disabled })),
      );
    }

    return (filteredOptions as NormalizedSelectOption[]).filter(
      (option) => !option.disabled,
    );
  }, [filteredOptions, groupedMode]);

  // Inline creation: one action at the foot of the menu, after the options, reachable with the arrow keys.
  const createEnabled = allowCreate && canCreate && !!onCreate && !disabled;
  const typedText = search.trim().replace(/\s+/g, " ");
  // An exact match is looked for in every option, not only in the ones the search left visible (the search compares the raw text, the match ignores case and extra spaces).
  const hasExactMatch =
    typedText !== "" &&
    flattenNormalizedOptions(normalizedOptions, groupedMode).some(
      (option) => normalizeSearchText(option.label) === normalizeSearchText(typedText),
    );
  const contextualCreate = createEnabled && typedText !== "" && (createOnExactMatch || !hasExactMatch);
  const createActionLabel = contextualCreate
    ? `Add "${typedText}"`
    : `Add New${createLabel ? ` ${createLabel}` : ""}`;
  // While the options load, or when loading them failed, there is nothing to match against: the action is hidden then.
  const createAvailable = createEnabled && !loading && !loadError;
  const createIndex = createAvailable ? selectableOptions.length : -1;
  const navigableCount = selectableOptions.length + (createAvailable ? 1 : 0);

  const findLabel = (val?: string | number) =>
    findNormalizedOptionLabel(normalizedOptions, groupedMode, val);

  const autoSelectedOptionsRef = useRef<string | null>(null);

  useEffect(() => {
    if (!autoSelectSingleOption) {
      autoSelectedOptionsRef.current = null;
      return;
    }
    if (!disabled && selectableOptions.length === 1) {
      const singleId = String(selectableOptions[0]?.id);
      
      if (autoSelectedOptionsRef.current === singleId) {
        return;
      }

      const current = fieldContextRef.current.currentValue ?? selectedValue;
      if (!hasDropdownValue(current)) {
        setTimeout(() => {
          if (!hasDropdownValue(fieldContextRef.current.currentValue ?? selectedValue)) {
            const fieldOnChange = fieldContextRef.current.fieldOnChange;
            fieldOnChange?.(singleId);
            onValueChange?.(singleId);
            if (value === undefined) {
              setInternalValue(singleId);
            }
            autoSelectedOptionsRef.current = singleId;
          }
        }, 0);
      }
    } else {
      autoSelectedOptionsRef.current = null;
    }
  }, [selectableOptions, disabled, selectedValue, onValueChange, value, autoSelectSingleOption]);

  const closeMenu = (restoreFocus = false) => {
    setIsOpen(false);
    setSearch("");
    setActiveIndex(-1);
    if (restoreFocus) {
      triggerRef.current?.focus();
    }
  };

  /** The user chose the create action: the menu closes (focus back on the trigger, so a dialog returns it there) and the caller takes over with the typed text. */
  const runCreate = () => {
    if (!createAvailable) {
      return;
    }
    const text = typedText;
    closeMenu(true);
    onCreate?.(text);
  };

  /** The letters typed on a dropdown without a search box, and when the last one was typed (type-ahead). */
  const typeAheadRef = useRef({ text: "", at: 0 });

  /** Type-ahead of a dropdown without a search box: adds the key to the letters typed within the last second and returns the index of the first option whose label starts with them (-1 when none does). */
  const findTypeAheadIndex = (key: string) => {
    const now = Date.now();
    const previous = typeAheadRef.current;
    const text = (now - previous.at < 1000 ? previous.text : "") + key.toLowerCase();
    typeAheadRef.current = { text, at: now };
    return selectableOptions.findIndex((option) => option.label.trim().toLowerCase().startsWith(text));
  };

  const openMenu = (preferredIndex?: number) => {
    if (disabled) {
      return;
    }
    setIsOpen(true);
    justOpenedRef.current = true;
    const current = fieldContextRef.current.currentValue;
    const selectedIdx = selectableOptions.findIndex((opt) =>
      areOptionIdsEqual(opt.id, current),
    );
    const nextIndex =
      preferredIndex !== undefined
        ? preferredIndex
        : selectedIdx; // nothing is highlighted until the person moves or types, so Enter alone never picks an option
    setActiveIndex(nextIndex);
  };

  const handleSelect = (val: string) => {
    if (disabled) {
      return;
    }
    setIsOpen(false);
    setSearch("");
    setActiveIndex(-1);
    if (value === undefined) {
      setInternalValue(val);
    }
    onValueChange?.(val);
  };

  const commitOption = (
    optionId: string | number,
    fieldOnChange?: (value: string) => void,
  ) => {
    const serializedId = serializeOptionIdForForm(optionId);
    fieldOnChange?.(serializedId);
    handleSelect(serializedId);
    triggerRef.current?.focus();
  };

  const handleClearSelection = (fieldOnChange?: (value: string) => void) => {
    if (disabled) {
      return;
    }
    closeMenu(false);
    if (value === undefined) {
      setInternalValue(undefined);
    }
    fieldOnChange?.("");
    onValueChange?.(undefined);
  };

  const updatePlacement = () => {
    if (
      !triggerRef.current ||
      typeof window === "undefined" ||
      !document.body
    ) {
      return;
    }

    try {
      setMenuStyle(
        computeFixedPortalPlacement(triggerRef.current, menuRef.current, {
          estimatedMenuHeight: 260,
        }),
      );
    } catch (error) {
      console.warn("Dropdown: Error calculating position", error);
    }
  };

  useEffect(() => {
    if (!isOpen) {
      return;
    }
    setActiveIndex((prev) => {
      if (navigableCount === 0) {
        return -1;
      }
      if (prev < 0) {
        return -1;
      }
      return Math.min(prev, navigableCount - 1);
    });
  }, [navigableCount, isOpen]);

  useEffect(() => {
    if (!isOpen || activeIndex < 0) {
      return;
    }
    const option = optionRefs.current[activeIndex];
    if (!option) {
      return;
    }
    if (justOpenedRef.current) {
      // A menu that has just opened shows the selected option in the middle of the list, not at its edge.
      justOpenedRef.current = false;
      const list = option.closest<HTMLElement>("[role='listbox']") ?? option.parentElement;
      if (list) {
        const shift = option.getBoundingClientRect().top - list.getBoundingClientRect().top - (list.clientHeight - option.offsetHeight) / 2;
        list.scrollTop += shift;
        return;
      }
    }
    option.scrollIntoView({ block: "nearest" });
  }, [activeIndex, isOpen]);

  const closeMenuRef = useLatest(closeMenu);
  const commitOptionRef = useLatest(commitOption);
  const runCreateRef = useLatest(runCreate);

  useEffect(() => {
    if (!isOpen || typeof window === "undefined" || !document.body) {
      return;
    }

    if (searchable) {
      requestAnimationFrame(() => {
        searchInputRef.current?.focus();
      });
    }

    const handleClickOutside = (event: MouseEvent | TouchEvent) => {
      try {
        const target = event.target as Node | null;
        if (!target) {
          return;
        }

        const trigger = triggerRef.current;
        const menu = menuRef.current;

        if (!trigger || !menu) {
          closeMenuRef.current(false);
          return;
        }

        const insideTrigger = trigger.contains(target);
        const insideMenu = menu.contains(target);

        if (!insideTrigger && !insideMenu) {
          closeMenuRef.current(false);
        }
      } catch (error) {
        console.warn("Dropdown: Error handling click outside", error);
      }
    };

    const handleMenuKeyDown = (event: KeyboardEvent) => {
      // A key the trigger already handled (Enter that opened the menu) is not handled again here.
      if (event.defaultPrevented) { return; }
      if (event.key === "Escape") {
        event.preventDefault();
        closeMenuRef.current(true);
        return;
      }

      if (event.key === "Tab") {
        const active = document.activeElement;
        const focusInMenu =
          !!menuRef.current?.contains(active) ||
          active === searchInputRef.current;

        closeMenuRef.current(false);

        if (focusInMenu && triggerRef.current) {
          event.preventDefault();
          triggerRef.current.focus({ preventScroll: true });
          moveFocusFromTrigger(triggerRef.current, event.shiftKey);
        }
        return;
      }

      if (navigableCount === 0) {
        return;
      }

      if (event.key === "ArrowDown") {
        event.preventDefault();
        setActiveIndex((prev) => {
          if (prev < navigableCount - 1) {
            return prev + 1;
          }
          return 0;
        });
        return;
      }

      if (event.key === "ArrowUp") {
        event.preventDefault();
        setActiveIndex((prev) => {
          if (prev > 0) {
            return prev - 1;
          }
          return navigableCount - 1;
        });
        return;
      }

      if (event.key === "Home") {
        event.preventDefault();
        setActiveIndex(0);
        return;
      }

      if (event.key === "End") {
        event.preventDefault();
        setActiveIndex(navigableCount - 1);
        return;
      }

      if (event.key === "Enter") {
        // Enter picks the highlighted option; with none highlighted, the first match only after a search was typed.
        const typed = (searchInputRef.current?.value ?? "").trim() !== "";
        const index = activeIndex >= 0 ? activeIndex : typed ? 0 : -1;
        // Enter on the create action is the explicit creation; typing text and pressing Enter never creates by itself.
        if (createIndex >= 0 && index === createIndex) {
          event.preventDefault();
          runCreateRef.current();
          return;
        }
        const option = selectableOptions[index];
        if (!option) {
          return;
        }
        event.preventDefault();
        commitOptionRef.current(option.id, fieldContextRef.current.fieldOnChange);
      }
    };

    const handleScrollOrResize = () => {
      updatePlacement();
    };

    updatePlacement();

    const timeoutId = setTimeout(() => {
      updatePlacement();
    }, 0);

    const rafId = requestAnimationFrame(() => {
      updatePlacement();
      setTimeout(() => {
        updatePlacement();
      }, 50);
    });

    document.addEventListener("mousedown", handleClickOutside, true);
    document.addEventListener("touchstart", handleClickOutside, true);
    document.addEventListener("keydown", handleMenuKeyDown);
    window.addEventListener("resize", handleScrollOrResize);
    window.addEventListener("scroll", handleScrollOrResize, true);

    return () => {
      clearTimeout(timeoutId);
      cancelAnimationFrame(rafId);
      document.removeEventListener("mousedown", handleClickOutside, true);
      document.removeEventListener("touchstart", handleClickOutside, true);
      document.removeEventListener("keydown", handleMenuKeyDown);
      window.removeEventListener("resize", handleScrollOrResize);
      window.removeEventListener("scroll", handleScrollOrResize, true);
    };
  }, [isOpen, activeIndex, selectableOptions, navigableCount, createIndex, searchable, closeMenuRef, commitOptionRef, runCreateRef]);

  const renderDropdown = (
    fieldValue?: string,
    fieldOnChange?: (value: string) => void,
    fieldError?: string,
  ) => {
    const currentValue = fieldValue !== undefined ? fieldValue : selectedValue;
    const mergedError = fieldError !== undefined ? fieldError : error;
    const selectedLabel = findLabel(currentValue);
    const allowClear =
      resolvePickerClearable(clearable, { showClearButton, hideClearButton }) &&
      hasDropdownValue(currentValue) &&
      !disabled;

    fieldContextRef.current = {
      currentValue,
      fieldOnChange,
    };

    const activeOptionId =
      isOpen && activeIndex >= 0 && selectableOptions[activeIndex]
        ? `${listboxId}-option-${toOptionIdentityKey(selectableOptions[activeIndex].id)}`
        : isOpen && createIndex >= 0 && activeIndex === createIndex
          ? `${listboxId}-create`
          : undefined;

    const getSelectableIndex = (optionId: string | number) =>
      selectableOptions.findIndex((option) =>
        areOptionIdsEqual(option.id, optionId),
      );

    const triggerErrorClasses = mergedError ? themeFieldBorderErrorClass : "";

    const handleTriggerKeyDown = (
      event: React.KeyboardEvent<HTMLDivElement>,
    ) => {
      if (disabled) {
        return;
      }

      if (event.key === "Tab") {
        if (isOpen) {
          closeMenu(false);
        }
        return;
      }

      if (event.key === "Escape") {
        if (isOpen) {
          event.preventDefault();
          closeMenu(true);
        }
        return;
      }

      // Without a search box, typed letters highlight the first option whose label starts with them (letters typed within a second add up); Enter picks it.
      if (!searchable && event.key.length === 1 && event.key !== " " && !event.ctrlKey && !event.metaKey && !event.altKey) {
        event.preventDefault();
        const index = findTypeAheadIndex(event.key);
        if (index < 0) {
          return;
        }
        if (isOpen) {
          setActiveIndex(index);
        } else {
          openMenu(index);
        }
        return;
      }

      // Typing on the closed field opens it with the typed character in the search box.
      if (searchable && event.key.length === 1 && event.key !== " " && !event.ctrlKey && !event.metaKey && !event.altKey) {
        event.preventDefault();
        if (isOpen) {
          setSearch(search + event.key);
        } else {
          openMenu();
          setSearch(event.key);
        }
        searchInputRef.current?.focus();
        return;
      }

      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        if (isOpen) {
          const index = activeIndex;
          const option = selectableOptions[index];
          if (createIndex >= 0 && index === createIndex) {
            runCreate();
          } else if (option) {
            commitOption(option.id, fieldOnChange);
          } else {
            closeMenu(true);
          }
        } else {
          openMenu();
        }
        return;
      }

      if (event.key === "ArrowDown") {
        event.preventDefault();
        if (!isOpen) {
          openMenu(0);
        } else {
          setActiveIndex((prev) => {
            if (navigableCount === 0) {
              return -1;
            }
            if (prev < navigableCount - 1) {
              return prev + 1;
            }
            return 0;
          });
        }
        return;
      }

      if (event.key === "ArrowUp") {
        event.preventDefault();
        if (!isOpen) {
          openMenu(
            navigableCount > 0 ? navigableCount - 1 : -1,
          );
        } else {
          setActiveIndex((prev) => {
            if (navigableCount === 0) {
              return -1;
            }
            if (prev > 0) {
              return prev - 1;
            }
            return navigableCount - 1;
          });
        }
      }
    };

    const renderOptionButton = (
      option: NormalizedSelectOption,
      groupDisabled?: boolean,
    ) => {
      const optionDisabled = isOptionDisabled(option, groupDisabled);
      const selectableIndex = getSelectableIndex(option.id);
      const isSelected = areOptionIdsEqual(option.id, currentValue);
      const isActive = !optionDisabled && selectableIndex === activeIndex;

      return (
        <button
          ref={(el) => {
            if (selectableIndex >= 0) {
              optionRefs.current[selectableIndex] = el;
            }
          }}
          id={`${listboxId}-option-${toOptionIdentityKey(option.id)}`}
          type="button"
          tabIndex={-1}
          disabled={optionDisabled}
          className={cn(
            "flex w-full cursor-pointer items-center justify-between rounded-md px-2 py-2 text-left",
            themeFormDropdownOptionClass,
            themeFormDropdownOptionHoverClass,
            isSelected && themeFormDropdownOptionSelectedClass,
            isActive && !isSelected && "bg-primary-50 dark:bg-primary-900/40",
            optionDisabled && themeFormDropdownOptionDisabledClass,
          )}
          role="option"
          aria-selected={isSelected}
          aria-disabled={optionDisabled || undefined}
          onMouseEnter={() => {
            if (!optionDisabled && selectableIndex >= 0) {
              setActiveIndex(selectableIndex);
            }
          }}
          onClick={(event) => {
            event.stopPropagation();
            if (optionDisabled) {
              return;
            }
            commitOption(option.id, fieldOnChange);
          }}
        >
          <span>{option.label}</span>
          {isSelected && (
            <AppIcon name="check" size="controlField" decorative />
          )}
        </button>
      );
    };

    return (
      <div
        className={cn(themeFieldWrapperClass, hideLabel && "gap-0!")}
        ref={containerRef}
      >
        <FormFieldLabel
          id={labelId}
          label={label}
          required={required}
          optional={optional}
          error={!!mergedError}
          infoTooltip={infoTooltip}
          labelAddon={labelAddon}
          hideLabel={hideLabel}
          labelAction={labelAction}
        />

        <div
          className={cn(
            "relative",
            actionButton && "flex min-w-0 items-stretch [&>[role=combobox]]:rounded-r-none",
          )}
        >
          <div
            ref={triggerRef}
            role="combobox"
            tabIndex={disabled ? -1 : (tabIndex ?? 0)}
            aria-labelledby={labelId}
            aria-haspopup="listbox"
            aria-expanded={isOpen}
            aria-controls={isOpen ? listboxId : undefined}
            aria-activedescendant={activeOptionId}
            aria-required={required || undefined}
            aria-invalid={!!mergedError || undefined}
            aria-disabled={disabled || undefined}
            aria-describedby={
              mergedError ? errorId : helperText ? helperId : undefined
            }
            id={fieldId}
            className={cn(
              themeSelectTriggerShellClass,
              actionButton && "min-w-0 flex-1",
              disabled ? undefined : themeFieldBaseClass,
              disabled && themeFieldShellClass,
              triggerErrorClasses,
              disabled && themeFieldDisabledClass,
              !disabled && className,
              compact && "h-8 text-sm",
            )}
            onClick={() => {
              if (disabled) {
                return;
              }
              if (isOpen) {
                closeMenu(false);
              } else {
                openMenu();
              }
            }}
            onKeyDown={handleTriggerKeyDown}
          >
            <span
              className={cn(
                themeSelectTriggerValueClass,
                "truncate",
                !selectedLabel &&
                  !mergedError &&
                  themeFormControlPlaceholderClass,
                !selectedLabel && mergedError && "text-danger-500",
              )}
            >
              {selectedLabel || placeholder}
            </span>
            <div className={themeSelectTriggerActionsClass}>
              {allowClear && (
                <button
                  type="button"
                  tabIndex={-1}
                  aria-label="Clear selection"
                  className={cn(themeControlClearButtonClass, "cursor-pointer")}
                  onMouseDown={(event) => {
                    event.preventDefault();
                  }}
                  onClick={(event) => {
                    event.stopPropagation();
                    handleClearSelection(fieldOnChange);
                  }}
                >
                  <AppIcon
                    name="clear"
                    size="controlClear"
                    className={themeControlClearIconClass}
                    decorative
                  />
                </button>
              )}
              <AppIcon
                name="chevronDown"
                size="controlChevron"
                className={cn(
                  themeControlChevronClass,
                  disabled && themeFieldDisabledIconClass,
                  isOpen && "rotate-180",
                  mergedError && "text-danger-500",
                )}
              />
            </div>
          </div>

          {actionButton}

          {isOpen &&
            !disabled &&
            typeof document !== "undefined" &&
            document.body &&
            createPortal(
              <div
                ref={menuRef}
                id={listboxId}
                className={cn(
                  "fixed animate-popup",
                  createEnabled ? "flex flex-col overflow-hidden" : "overflow-auto",
                  resolveFormControlPortalLayerClass(),
                  themeFormControlMenuClass,
                  menuStyle.placement === "top" && "animate-popup-top",
                )}
                style={{
                  top: `${menuStyle.top}px`,
                  left: `${menuStyle.left}px`,
                  width: menuStyle.width > 0 ? `${menuStyle.width}px` : "auto",
                  minWidth: "256px",
                  maxHeight: `${menuStyle.maxHeight}px`,
                }}
                role="listbox"
                onMouseDown={(e) => {
                  e.stopPropagation();
                }}
              >
                {searchable && (
                  <div className={themeFormControlMenuSearchShellClass}>
                    <div className={themeFormControlMenuSearchInputClass}>
                      <AppIcon
                        name="search"
                        size="controlField"
                        className={themeControlIconClass}
                      />
                      <input
                        ref={searchInputRef}
                        type="text"
                        tabIndex={-1}
                        className={cn(
                          "w-full bg-transparent outline-none",
                          themeFormControlTextClass,
                          "text-slate-800 dark:text-slate-100",
                        )}
                        placeholder={searchPlaceholder}
                        value={search}
                        onChange={(e) => {
                          setSearch(e.target.value);
                        }}
                        onClick={(e) => {
                          e.stopPropagation();
                        }}
                      />
                    </div>
                  </div>
                )}
                <div className={cn("p-1", createEnabled && "min-h-0 flex-1 overflow-auto")}>
                  {groupedMode
                    ? (filteredOptions as NormalizedOptionGroup[]).map(
                        (group, groupIndex) => {
                          const groupHeadingId = createGroupHeadingId(
                            listboxId,
                            group.label,
                            groupIndex,
                          );
                          return (
                            <div
                              key={`${group.label}-${groupIndex}`}
                              role="group"
                              aria-labelledby={groupHeadingId}
                            >
                              <FormDropdownGroupHeading
                                id={groupHeadingId}
                                label={group.label}
                                showDivider={groupIndex > 0}
                              />
                              <div className={themeFormDropdownGroupOptionsClass}>
                                {group.options.map((option) => (
                                  <React.Fragment
                                    key={createGroupedOptionRenderKey(
                                      groupIndex,
                                      option.id,
                                    )}
                                  >
                                    {renderOptionButton(option, group.disabled)}
                                  </React.Fragment>
                                ))}
                              </div>
                            </div>
                          );
                        },
                      )
                    : (filteredOptions as NormalizedSelectOption[]).map(
                        (option) => (
                          <React.Fragment
                            key={toOptionIdentityKey(option.id)}
                          >
                            {renderOptionButton(option)}
                          </React.Fragment>
                        ),
                      )}
                  {loading && (
                    <div
                      role="status"
                      className={cn(
                        "flex items-center justify-center gap-2 px-2 py-2 text-foreground-muted",
                        themeFormControlTextClass,
                      )}
                    >
                      <AppIcon name="loader2" size="controlField" className="animate-spin" decorative />
                      Loading...
                    </div>
                  )}
                  {!loading && loadError && (
                    <div
                      role="alert"
                      className={cn(
                        "px-2 py-2 text-center text-danger-500",
                        themeFormControlTextClass,
                      )}
                    >
                      {loadError}
                    </div>
                  )}
                  {!loading && !loadError && selectableOptions.length === 0 && (
                    <div
                      role={createEnabled ? "status" : undefined}
                      className={cn(
                        "px-2 py-2 text-center text-foreground-muted",
                        themeFormControlTextClass,
                      )}
                    >
                      {createEnabled ? "No matching records found." : "No results found"}
                    </div>
                  )}
                </div>
                {createAvailable && (
                  <div className="shrink-0 border-t border-line p-1">
                    <button
                      ref={(el) => {
                        optionRefs.current[createIndex] = el;
                      }}
                      id={`${listboxId}-create`}
                      type="button"
                      tabIndex={-1}
                      role="option"
                      aria-selected={false}
                      className={cn(
                        "flex w-full cursor-pointer items-center gap-2 rounded-md px-2 py-2 text-left font-medium text-primary-600 dark:text-primary-400",
                        themeFormControlTextClass,
                        themeFormDropdownOptionHoverClass,
                        activeIndex === createIndex && "bg-primary-50 dark:bg-primary-900/40",
                      )}
                      onMouseEnter={() => {
                        setActiveIndex(createIndex);
                      }}
                      onClick={(event) => {
                        event.stopPropagation();
                        runCreate();
                      }}
                    >
                      <AppIcon name="plus" size="controlField" decorative />
                      <span className="truncate">{createActionLabel}</span>
                    </button>
                  </div>
                )}
              </div>,
              document.body,
            )}
        </div>

        <FormFieldFeedback
          helperText={helperText}
          error={mergedError}
          helperId={helperId}
          errorId={errorId}
          reserve={Boolean(label) && !hideLabel}
        />
      </div>
    );
  };

  if (control && name) {
    return (
      <Controller
        control={control}
        name={name as Path<TFieldValues>}
        rules={rules}
        render={({ field, fieldState }) =>
          renderDropdown(
            field.value as string,
            field.onChange,
            fieldState.error?.message,
          )
        }
      />
    );
  }

  return renderDropdown(undefined, undefined, undefined);
};

export const Dropdown = React.memo(DropdownInner) as typeof DropdownInner;
