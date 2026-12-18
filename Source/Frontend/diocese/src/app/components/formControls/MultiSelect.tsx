import React, { useEffect, useId, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { cn } from "@app/utilities/cn";
import { useLatest } from "@app/hooks/useLatest";
import { FormFieldLabel } from "./FormFieldLabel";
import type {
  FormFieldInfoTooltipProp,
  SelectClearableProp,
} from "./formControlFieldProps";
import {
  DEFAULT_SELECT_CLEARABLE,
  hasMultiSelectValues,
  resolvePickerClearable,
} from "./formControlDefaults";
import { computeFixedPortalPlacement } from "@designSystem/layouts/utilities/fixedPortalPlacement";
import { Controller } from "react-hook-form";
import type { Control, FieldValues, Path, RegisterOptions } from "react-hook-form";
import {
  themeControlClearButtonClass,
  themeControlClearIconClass,
  themeControlChevronClass,
  themeControlIconClass,
  themeFieldBorderErrorClass,
  themeFieldDisabledClass,
  themeFieldDisabledIconClass,
  themeFormControlMenuClass,
  themeFormControlMenuSearchInputClass,
  themeFormControlMenuSearchShellClass,
  resolveFormControlPortalLayerClass,
  themeFormControlTextClass,
  themeFormDropdownOptionClass,
  themeFormDropdownOptionDisabledClass,
  themeFormDropdownGroupOptionsClass,
  themeFormDropdownOptionHoverClass,
  themeFormDropdownOptionSelectedClass,
  themeMultiSelectChipClass,
  themeMultiSelectTriggerValueSingleLineClass,
  themeMultiSelectFieldBaseClass,
  themeMultiSelectTriggerShellClass,
  themeMultiSelectTriggerValueClass,
  themeMultiSelectTriggerValueScrollClass,
  themeMultiSelectTriggerActionsClass,
  themeFormControlPlaceholderClass,
} from "@designSystem/theme/styles/componentStyle";
import { AppIcon } from "@app/components/icons";
import { FormDropdownGroupHeading } from "./FormDropdownGroupHeading";
import {
  areOptionIdsEqual,
  createGroupHeadingId,
  createGroupedOptionRenderKey,
  filterFlatOptions,
  filterGroupedOptions,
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

export type MultiSelectOption = SelectOption;

export type MultiSelectOptionGroup = SelectOptionGroup;

export type MultiSelectOptions = SelectOption[] | SelectOptionGroup[];

/**
 * Creatable mode (`creatable`): the person types in the search box of the menu; a text that matches no option offers "No results found." and a button `Add "{text}" as new {createLabel}`.
 * The button (or Enter on it) adds the text as a chosen entry of its own, shown at once as a chip, and clears the box.
 *
 * Value representation: `value` holds the ids of the chosen existing options, as before. The entries the person typed are kept apart, as plain texts, in `createdItems` (controlled; the control
 * keeps its own list when it is not given) and every change of that list (an add, a chip removed, Clear Selection) is reported through `onCreatedItemsChange(next)`. The bound
 * `FormMultiSelect` keeps that list in a second form field (`createdName`). An entry is never added twice (case-insensitive, against the options and the entries already added), an empty text
 * is never offered, and a text that equals an option only shows that option so it can be picked. `createValidate` can refuse a text with an inline message; the control knows nothing about
 * what the entries mean.
 */
interface CreatableMultiSelectProps {
  /** Turns the creatable mode on (needs `searchable`, which is the default). */
  creatable?: boolean;
  /** The noun in the add button: `Add "x" as new {createLabel}`. */
  createLabel?: string;
  /** The texts the person added, shown as chips after the chosen options. */
  createdItems?: string[];
  /** The list of added texts changed (a text added, one removed, or all cleared). */
  onCreatedItemsChange?: (items: string[]) => void;
  /** Checks a text before it is added: returns the message to show inline (the add is refused), or nothing when it is acceptable. The text is trimmed. */
  createValidate?: (text: string) => string | undefined;
  /** The longest text the person may type to add. */
  createMaxLength?: number;
  /** Tells that a typed text is the same as an option, besides the label comparison the control always makes (for example the code inside a label); such a text is not offered for adding. */
  createMatches?: (text: string, optionLabel: string) => boolean;
}

interface BaseMultiSelectProps
  extends FormFieldInfoTooltipProp, SelectClearableProp, CreatableMultiSelectProps {
  options: MultiSelectOptions;
  /** When true, `options` is interpreted as grouped sections. */
  isGrouped?: boolean;
  label?: string;
  placeholder?: string;
  helperText?: string;
  error?: string;
  disabled?: boolean;
  searchable?: boolean;
  /** The search text changed. When given, the options are the caller's answer to it (a server-side list) and are not filtered here. */
  onSearchChange?: (text: string) => void;
  /** The options are being fetched: the menu shows the loader and offers no add button until they are known. */
  loading?: boolean;
  /** Show required asterisk in label (validation still handled by rules) */
  required?: boolean;
  /** Show “(optional)” suffix when the field is not required */
  optional?: boolean;
  /** Visually hide the label (keeps it accessible via sr-only). Useful inside table cells. */
  hideLabel?: boolean;
  /** Let the selected chips wrap and scroll inside the field (capped height). Without it the field stays one line: the first chip, cut with dots when long, and a "+N" count. */
  scrollable?: boolean;
  className?: string;
  /** Controlled value (when not using react-hook-form) */
  value?: string[];
  /** Default value for uncontrolled mode */
  defaultValue?: string[];
  /** Change handler for uncontrolled/controlled usage outside of react-hook-form */
  onValueChange?: (value: string[]) => void;
  tabIndex?: number;
  /** Optional action button placed directly to the right of the field (for example the + of a quick add). */
  actionButton?: React.ReactNode;
}

export interface MultiSelectProps<
  TFieldValues extends FieldValues = FieldValues,
> extends BaseMultiSelectProps {
  /** react-hook-form control object for controlled forms */
  control?: Control<TFieldValues>;
  /** Field name for react-hook-form (required when control is provided) */
  name?: string;
  /** Validation rules for react-hook-form */
  rules?: RegisterOptions<TFieldValues>;
}

interface MultiSelectFieldContext {
  currentSelected: string[];
  fieldOnChange?: (val: string[]) => void;
}

const MultiSelectInner = <TFieldValues extends FieldValues = FieldValues>({
  options,
  isGrouped = false,
  label = "Multi-Select Dropdown",
  placeholder = "Select items...",
  helperText,
  error,
  disabled,
  searchable = true,
  onSearchChange,
  loading = false,
  creatable = false,
  createLabel = "item",
  createdItems,
  onCreatedItemsChange,
  createValidate,
  createMaxLength,
  createMatches,
  clearable = DEFAULT_SELECT_CLEARABLE,
  showClearButton,
  hideClearButton,
  required,
  optional,
  hideLabel = false,
  scrollable = false,
  infoTooltip,
  className,
  value,
  defaultValue,
  onValueChange,
  control,
  name,
  rules,
  tabIndex,
  actionButton,
}: MultiSelectProps<TFieldValues>) => {
  const generatedId = useId();
  const fieldId = name ?? `multiselect-${generatedId.replace(/:/g, "")}`;
  const labelId = `${fieldId}-label`;
  const listboxId = `${fieldId}-listbox`;
  const helperId = `${fieldId}-helper`;
  const errorId = `${fieldId}-error`;

  const [isOpen, setIsOpen] = useState(false);
  const [search, setSearchText] = useState("");
  const [createError, setCreateError] = useState<string>();
  const setSearch = (text: string) => {
    setSearchText(text);
    setCreateError(undefined);
    onSearchChange?.(text);
  };
  const [activeIndex, setActiveIndex] = useState(-1);
  const [internalValue, setInternalValue] = useState<string[]>(
    defaultValue ?? [],
  );
  const [internalCreated, setInternalCreated] = useState<string[]>([]);
  const containerRef = useRef<HTMLDivElement>(null);
  const menuRef = useRef<HTMLDivElement | null>(null);
  const triggerRef = useRef<HTMLDivElement | null>(null);
  const searchInputRef = useRef<HTMLInputElement | null>(null);
  const optionRefs = useRef<(HTMLButtonElement | null)[]>([]);
  const fieldContextRef = useRef<MultiSelectFieldContext>({
    currentSelected: [],
  });
  const [menuStyle, setMenuStyle] = useState<{
    top: number;
    left: number;
    width: number;
    placement: "top" | "bottom";
    maxHeight: number;
  }>({ top: 0, left: 0, width: 0, placement: "bottom", maxHeight: 240 });

  const selected = value ?? internalValue;
  const created = createdItems ?? internalCreated;
  const groupedMode = isGroupedOptionsArray(options ?? [], isGrouped);

  const normalizedOptions = useMemo<
    NormalizedSelectOption[] | NormalizedOptionGroup[]
  >(() => normalizeSelectOptions(options ?? [], groupedMode), [groupedMode, options]);

  const flatOptions = useMemo(
    () => flattenNormalizedOptions(normalizedOptions, groupedMode),
    [groupedMode, normalizedOptions],
  );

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
        group.options.filter(
          (option) => !isOptionDisabled(option, group.disabled),
        ),
      );
    }

    return (filteredOptions as NormalizedSelectOption[]).filter(
      (option) => !option.disabled,
    );
  }, [filteredOptions, groupedMode]);

  // Creatable mode: the add action is one more row after the options, reachable with the arrow keys.
  const createEnabled = creatable && searchable && !disabled;
  const typedText = search.trim();
  const normalizedTyped = normalizeSearchText(typedText);
  const matchesOption =
    typedText !== "" &&
    flatOptions.some(
      (option) =>
        normalizeSearchText(option.label) === normalizedTyped ||
        createMatches?.(typedText, option.label) === true,
    );
  const isAlreadyAdded =
    typedText !== "" &&
    created.some((item) => normalizeSearchText(item) === normalizedTyped);
  // While the options load there is nothing to compare the text with, so the action is hidden.
  const createAvailable =
    createEnabled && !loading && typedText !== "" && !matchesOption && !isAlreadyAdded;
  const createIndex = createAvailable ? selectableOptions.length : -1;
  const navigableCount = selectableOptions.length + (createAvailable ? 1 : 0);

  const setCreated = (next: string[]) => {
    if (createdItems === undefined) {
      setInternalCreated(next);
    }
    onCreatedItemsChange?.(next);
  };

  /** Adds the typed text as a chosen entry (refused with an inline message when `createValidate` says so) and clears the box. */
  const addCreated = () => {
    if (!createAvailable) { return; }
    const message = createValidate?.(typedText);
    if (message) {
      setCreateError(message);
      return;
    }
    setCreated([...created, typedText]);
    setSearch("");
    requestAnimationFrame(() => {
      searchInputRef.current?.focus();
    });
  };

  const removeCreated = (item: string) => {
    if (disabled) { return; }
    setCreated(created.filter((existing) => existing !== item));
  };

  const setSelected = (next: string[]) => {
    if (value === undefined) {
      setInternalValue(next);
    }
    onValueChange?.(next);
  };

  const toggleOption = (
    optionId: string | number,
    externalOnChange?: (val: string[]) => void,
    currentSelectedList?: string[],
    optionDisabled = false,
  ) => {
    if (optionDisabled) {
      return;
    }

    const base = currentSelectedList ?? selected;
    const isSelected = base.some((selectedId) =>
      areOptionIdsEqual(selectedId, optionId),
    );
    const serializedId = serializeOptionIdForForm(optionId);
    const next = isSelected
      ? base.filter((selectedId) => !areOptionIdsEqual(selectedId, optionId))
      : [...base, serializedId];

    setSelected(next);
    externalOnChange?.(next);
  };

  const handleClear = (
    externalOnChange?: (val: string[]) => void,
    currentSelectedList?: string[],
  ) => {
    if (disabled) { return; }
    if (currentSelectedList?.length === 0 && created.length === 0) { return; }
    const empty: string[] = [];
    setSelected(empty);
    externalOnChange?.(empty);
    if (created.length > 0) { setCreated(empty); }
    setIsOpen(false);
    triggerRef.current?.focus();
  };

  const openMenu = () => {
    if (disabled) { return; }
    setIsOpen(true);
  };

  const closeMenu = (returnFocus = true) => {
    setIsOpen(false);
    setActiveIndex(-1);
    if (returnFocus) {
      triggerRef.current?.focus();
    }
  };

  const updatePlacement = () => {
    if (!triggerRef.current || typeof window === "undefined" || !document.body) { return; }

    try {
      setMenuStyle(
        computeFixedPortalPlacement(triggerRef.current, menuRef.current, {
          estimatedMenuHeight: 260,
        }),
      );
    } catch (placementError) {
      console.warn("MultiSelect: Error calculating position", placementError);
    }
  };

  useEffect(() => {
    if (!isOpen) {
      setActiveIndex(-1);
      return;
    }

    setActiveIndex(-1); // nothing is highlighted until the person moves or types, so Enter alone never adds an option

    if (searchable) {
      requestAnimationFrame(() => {
        const input = searchInputRef.current;
        if (!input) { return; }
        const wasFocused = document.activeElement === input;
        input.focus();
        // A text typed on the closed field was moved into the box: the caret goes after it.
        if (creatable && !wasFocused) {
          input.setSelectionRange(input.value.length, input.value.length);
        }
      });
    }
  }, [isOpen, searchable, selectableOptions, navigableCount, creatable]);

  useEffect(() => {
    if (!isOpen) { return; }
    setActiveIndex((prev) => {
      if (navigableCount === 0) { return -1; }
      if (prev < 0) { return -1; }
      return Math.min(prev, navigableCount - 1);
    });
  }, [navigableCount, isOpen]);

  useEffect(() => {
    if (!isOpen || activeIndex < 0) { return; }
    optionRefs.current[activeIndex]?.scrollIntoView({ block: "nearest" });
  }, [activeIndex, isOpen]);

  const toggleOptionRef = useLatest(toggleOption);
  const addCreatedRef = useLatest(addCreated);

  useEffect(() => {
    if (!isOpen || typeof window === "undefined" || !document.body) { return; }

    const handleClickOutside = (event: MouseEvent | TouchEvent) => {
      try {
        const target = event.target as Node | null;
        if (!target) { return; }

        const trigger = triggerRef.current;
        const menu = menuRef.current;
        const container = containerRef.current;

        if (!container) {
          closeMenu(false);
          return;
        }

        const insideContainer = container.contains(target);
        const insideTrigger = trigger?.contains(target);
        const insideMenu = menu?.contains(target);

        if (!insideContainer && !insideTrigger && !insideMenu) {
          closeMenu(false);
        }
      } catch (clickError) {
        console.warn("MultiSelect: Error handling click outside", clickError);
      }
    };

    const handleMenuKeyDown = (event: KeyboardEvent) => {
      // A key the trigger already handled (Enter that opened the menu) is not handled again here.
      if (event.defaultPrevented) { return; }
      if (event.key === "Escape") {
        event.preventDefault();
        closeMenu(true);
        return;
      }

      if (event.key === "Tab") {
        closeMenu(false);
        return;
      }

      if (navigableCount === 0) { return; }

      const isSearchFocused = document.activeElement === searchInputRef.current;

      if (event.key === "ArrowDown") {
        event.preventDefault();
        setActiveIndex((prev) => {
          if (prev < navigableCount - 1) { return prev + 1; }
          return 0;
        });
        return;
      }

      if (event.key === "ArrowUp") {
        event.preventDefault();
        setActiveIndex((prev) => {
          if (prev > 0) { return prev - 1; }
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
        if (createAvailable && index === createIndex) {
          event.preventDefault();
          addCreatedRef.current();
          return;
        }
        const option = selectableOptions[index];
        if (!option) { return; }
        event.preventDefault();
        toggleOptionRef.current(
          option.id,
          fieldContextRef.current.fieldOnChange,
          fieldContextRef.current.currentSelected,
          isOptionDisabled(option),
        );
        if (!isSearchFocused) {
          triggerRef.current?.focus();
        }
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
  }, [isOpen, activeIndex, selectableOptions, toggleOptionRef, addCreatedRef, navigableCount, createAvailable, createIndex]);

  const renderMultiSelect = (
    fieldValue?: string[],
    fieldOnChange?: (val: string[]) => void,
    fieldError?: string,
  ) => {
    const currentSelected = fieldValue !== undefined ? fieldValue : selected;
    const mergedError = fieldError !== undefined ? fieldError : error;

    fieldContextRef.current = {
      currentSelected,
      fieldOnChange,
    };

    const activeOptionId =
      isOpen && activeIndex >= 0 && selectableOptions[activeIndex]
        ? `${listboxId}-option-${toOptionIdentityKey(selectableOptions[activeIndex].id)}`
        : isOpen && createAvailable && activeIndex === createIndex
          ? `${listboxId}-create`
          : undefined;
    const allowClear =
      resolvePickerClearable(clearable, { showClearButton, hideClearButton }) &&
      (hasMultiSelectValues(currentSelected) || created.length > 0) &&
      !disabled;
    const chipCount = currentSelected.length + created.length;
    // Without `scrollable` the field keeps its one-line height: the first chip is shown (cut with dots when long) and the rest is a "+N" count.
    const oneLine = !scrollable;
    const collapsed = oneLine && chipCount > 1;
    const visibleSelected = collapsed ? currentSelected.slice(0, 1) : currentSelected;
    const visibleCreated = collapsed ? created.slice(0, Math.max(0, 1 - visibleSelected.length)) : created;
    const hiddenCount = chipCount - visibleSelected.length - visibleCreated.length;
    const chipLabelOf = (id: string | number) => flatOptions.find((opt) => areOptionIdsEqual(opt.id, id))?.label ?? String(id);
    const hiddenTitle = [...currentSelected.slice(visibleSelected.length).map(chipLabelOf), ...created.slice(visibleCreated.length)].join(", ");

    const handleTriggerKeyDown = (
      event: React.KeyboardEvent<HTMLDivElement>,
    ) => {
      if (disabled) { return; }

      if (event.key === "Tab") {
        if (isOpen) { closeMenu(false); }
        return;
      }

      if (event.key === "Escape") {
        if (isOpen) {
          event.preventDefault();
          closeMenu(true);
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
          closeMenu(true);
        } else {
          openMenu();
        }
        return;
      }

      if (event.key === "ArrowDown") {
        event.preventDefault();
        if (!isOpen) {
          openMenu();
          setActiveIndex(navigableCount > 0 ? 0 : -1);
        } else {
          setActiveIndex((prev) => {
            if (navigableCount === 0) { return -1; }
            if (prev < navigableCount - 1) { return prev + 1; }
            return 0;
          });
        }
        return;
      }

      if (event.key === "ArrowUp") {
        event.preventDefault();
        if (!isOpen) {
          openMenu();
          setActiveIndex(navigableCount > 0 ? navigableCount - 1 : -1);
        } else {
          setActiveIndex((prev) => {
            if (navigableCount === 0) { return -1; }
            if (prev > 0) { return prev - 1; }
            return navigableCount - 1;
          });
        }
        return;
      }

      // Creatable: typing on the closed field opens the menu with the typed character in the box.
      if (
        createEnabled &&
        !isOpen &&
        event.key.length === 1 &&
        !event.ctrlKey &&
        !event.metaKey &&
        !event.altKey
      ) {
        event.preventDefault();
        setSearch(event.key);
        openMenu();
      }
    };

    const getSelectableIndex = (optionId: string | number) =>
      selectableOptions.findIndex((option) =>
        areOptionIdsEqual(option.id, optionId),
      );

    const renderOptionButton = (
      option: NormalizedSelectOption,
      groupDisabled?: boolean,
    ) => {
      const optionDisabled = isOptionDisabled(option, groupDisabled);
      const optionId = option.id;
      const isSelected = currentSelected.some((selectedId) =>
        areOptionIdsEqual(selectedId, optionId),
      );
      const selectableIndex = getSelectableIndex(optionId);
      const isActive = !optionDisabled && selectableIndex === activeIndex;

      return (
        <button
          ref={(el) => {
            if (selectableIndex >= 0) {
              optionRefs.current[selectableIndex] = el;
            }
          }}
          type="button"
          tabIndex={-1}
          id={`${listboxId}-option-${toOptionIdentityKey(optionId)}`}
          disabled={optionDisabled}
          className={cn(
            "flex w-full cursor-pointer items-center justify-between rounded-md px-2 py-2 text-left",
            themeFormDropdownOptionClass,
            themeFormDropdownOptionHoverClass,
            isSelected && themeFormDropdownOptionSelectedClass,
            isActive &&
              "ring-1 ring-inset ring-primary-500/40 dark:ring-primary-400/50",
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
            toggleOption(
              optionId,
              fieldOnChange,
              currentSelected,
              isOptionDisabled(option, groupDisabled),
            );
          }}
        >
          <span>{option.label}</span>
          {isSelected && (
            <AppIcon name="check" size="controlField" decorative />
          )}
        </button>
      );
    };

    const triggerErrorClasses = mergedError ? themeFieldBorderErrorClass : "";

    return (
      <div className="relative" ref={containerRef}>
        <FormFieldLabel
          id={labelId}
          label={label}
          htmlFor={fieldId}
          required={required}
          optional={optional}
          error={!!mergedError}
          infoTooltip={infoTooltip}
          hideLabel={hideLabel}
          className="mb-1 block"
        />
        <div className={cn(actionButton && "flex min-w-0 items-stretch [&>[role=combobox]]:rounded-r-none")}>
        <div
          ref={triggerRef}
          id={fieldId}
          role="combobox"
          tabIndex={disabled ? -1 : (tabIndex ?? 0)}
          aria-labelledby={labelId}
          aria-controls={listboxId}
          aria-haspopup="listbox"
          aria-expanded={isOpen}
          aria-disabled={disabled || undefined}
          aria-required={required || undefined}
          aria-invalid={!!mergedError || undefined}
          aria-busy={loading || undefined}
          aria-activedescendant={activeOptionId}
          aria-describedby={
            mergedError ? errorId : helperText ? helperId : undefined
          }
          className={cn(
            themeMultiSelectTriggerShellClass,
            actionButton && "min-w-0 flex-1",
            themeMultiSelectFieldBaseClass,
            triggerErrorClasses,
            disabled && themeFieldDisabledClass,
            (oneLine || chipCount <= 1) && "items-center",
            className,
          )}
          onClick={() => {
            if (disabled) { return; }
            setIsOpen((prev) => !prev);
          }}
          onKeyDown={handleTriggerKeyDown}
        >
          <div className={cn(themeMultiSelectTriggerValueClass, scrollable ? themeMultiSelectTriggerValueScrollClass : themeMultiSelectTriggerValueSingleLineClass)}>
            {chipCount === 0 && (
              <span
                className={cn(
                  "min-w-0 max-w-full truncate",
                  !mergedError && themeFormControlPlaceholderClass,
                  mergedError && "text-danger-500",
                )}
              >
                {placeholder}
              </span>
            )}
            {visibleSelected.map((selectedId) => {
              const chipLabel =
                flatOptions.find((opt) =>
                  areOptionIdsEqual(opt.id, selectedId),
                )?.label ?? String(selectedId);
              return (
                <span
                  key={toOptionIdentityKey(selectedId)}
                  className={cn(themeMultiSelectChipClass, collapsed && "min-w-0")}
                >
                  <span className="min-w-0 truncate" title={chipLabel}>
                    {chipLabel}
                  </span>
                  {!disabled && (
                    <button
                      type="button"
                      tabIndex={-1}
                      disabled={disabled}
                      className={cn(
                        themeControlClearButtonClass,
                        "cursor-pointer",
                      )}
                      onMouseDown={(e) => {
                        e.preventDefault();
                        e.stopPropagation();
                      }}
                      onClick={(e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        if (disabled) { return; }
                        toggleOption(selectedId, fieldOnChange, currentSelected);
                      }}
                      aria-label={`Remove ${chipLabel}`}
                    >
                      <AppIcon
                        name="clear"
                        size="controlClear"
                        className={themeControlClearIconClass}
                        decorative
                      />
                    </button>
                  )}
                </span>
              );
            })}
            {visibleCreated.map((item) => (
              <span key={`created:${item}`} className={cn(themeMultiSelectChipClass, collapsed && "min-w-0")}>
                <span className="min-w-0 truncate" title={item}>
                  {item}
                </span>
                {!disabled && (
                  <button
                    type="button"
                    tabIndex={-1}
                    className={cn(themeControlClearButtonClass, "cursor-pointer")}
                    onMouseDown={(e) => {
                      e.preventDefault();
                      e.stopPropagation();
                    }}
                    onClick={(e) => {
                      e.preventDefault();
                      e.stopPropagation();
                      removeCreated(item);
                    }}
                    aria-label={`Remove ${item}`}
                  >
                    <AppIcon
                      name="clear"
                      size="controlClear"
                      className={themeControlClearIconClass}
                      decorative
                    />
                  </button>
                )}
              </span>
            ))}
            {hiddenCount > 0 && (
              <span className={cn(themeMultiSelectChipClass, "shrink-0")} title={hiddenTitle} aria-label={`${hiddenCount} more selected`}>
                +{hiddenCount}
              </span>
            )}
          </div>

          <div
            className={cn(
              themeMultiSelectTriggerActionsClass,
              (oneLine || chipCount <= 1) ? "self-center pt-0" : "self-start h-8 pt-0", // one chip or none: the icons are centred; when the chips wrap they stay on the first line
            )}
          >
            {allowClear && (
              <button
                type="button"
                tabIndex={-1}
                className={cn(themeControlClearButtonClass, "cursor-pointer")}
                aria-label="Clear selection"
                onMouseDown={(event) => {
                  event.preventDefault();
                  event.stopPropagation();
                }}
                onClick={(e) => {
                  e.preventDefault();
                  e.stopPropagation();
                  handleClear(fieldOnChange, currentSelected);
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
              decorative
            />
          </div>
        </div>
          {actionButton}
        </div>

        {isOpen &&
          !disabled &&
          typeof document !== "undefined" &&
          document.body &&
          createPortal(
            <div
              ref={menuRef}
              id={listboxId}
                className={cn(
                  "fixed overflow-auto animate-popup",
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
              aria-multiselectable="true"
              aria-labelledby={labelId}
              onMouseDown={(e) => { e.stopPropagation(); }}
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
                        "w-full bg-transparent outline-none text-slate-800 dark:text-slate-100",
                        themeFormControlTextClass,
                      )}
                      placeholder={creatable ? "Search or type to add..." : "Search..."}
                      maxLength={creatable ? createMaxLength : undefined}
                      autoComplete="off"
                      value={search}
                      onChange={(e) => { setSearch(e.target.value); }}
                      onClick={(e) => { e.stopPropagation(); }}
                      onKeyDown={(e) => {
                        if (e.key === "Escape") {
                          e.preventDefault();
                          closeMenu(true);
                        }
                        if (e.key === "Tab") {
                          closeMenu(false);
                        }
                      }}
                      aria-label={`Search ${label}`}
                    />
                  </div>
                </div>
              )}
              <div className="p-1">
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
                        <React.Fragment key={toOptionIdentityKey(option.id)}>
                          {renderOptionButton(option)}
                        </React.Fragment>
                      ),
                    )}
                {loading && (
                  <div
                    role="status"
                    className={cn(
                      "flex items-center justify-center gap-2 px-2 py-2 text-slate-500 dark:text-slate-400",
                      themeFormControlTextClass,
                    )}
                  >
                    <AppIcon name="loader2" size="controlField" className="animate-spin" decorative />
                    Loading...
                  </div>
                )}
                {!loading && selectableOptions.length === 0 && (
                  <div
                    className={cn(
                      "px-2 py-2 text-center text-slate-500 dark:text-slate-400",
                      themeFormControlTextClass,
                    )}
                  >
                    {creatable ? "No results found." : "No results found"}
                  </div>
                )}
                {createEnabled && isAlreadyAdded && (
                  <div
                    role="status"
                    className={cn(
                      "px-2 py-2 text-center text-slate-500 dark:text-slate-400",
                      themeFormControlTextClass,
                    )}
                  >
                    {`"${typedText}" is already added.`}
                  </div>
                )}
                {createAvailable && (
                  <div className="mt-1 border-t border-line pt-1">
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
                        activeIndex === createIndex &&
                          "ring-1 ring-inset ring-primary-500/40 dark:ring-primary-400/50",
                      )}
                      onMouseEnter={() => {
                        setActiveIndex(createIndex);
                      }}
                      onClick={(event) => {
                        event.stopPropagation();
                        addCreated();
                      }}
                    >
                      <AppIcon name="plus" size="controlField" decorative />
                      <span className="min-w-0 truncate">{`Add "${typedText}" as new ${createLabel}`}</span>
                    </button>
                    {createError && (
                      <p
                        className="px-2 pb-1 text-xs text-danger-500"
                        role="alert"
                        aria-live="polite"
                      >
                        {createError}
                      </p>
                    )}
                  </div>
                )}
              </div>
            </div>,
            document.body,
          )}

        {helperText && !mergedError && (
          <p
            id={helperId}
            className="mt-1 text-xs text-secondary-500 dark:text-secondary-400"
          >
            {helperText}
          </p>
        )}
        {mergedError && (
          <p
            id={errorId}
            className="mt-1 text-xs text-danger-500"
            role="alert"
            aria-live="polite"
          >
            {mergedError}
          </p>
        )}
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
          renderMultiSelect(
            field.value as string[],
            field.onChange,
            fieldState.error?.message,
          )
        }
      />
    );
  }

  return renderMultiSelect(undefined, undefined, undefined);
};

export const MultiSelect = React.memo(
  MultiSelectInner,
) as typeof MultiSelectInner;
