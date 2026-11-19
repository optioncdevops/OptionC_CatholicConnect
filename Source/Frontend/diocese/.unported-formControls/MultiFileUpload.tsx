import { useEffect, useId, useMemo, useRef, useState } from "react";
import type { ReactNode } from "react";
import { FileDropZone } from "./fileUpload/partials/FileDropZone";
import { FileSelectedCard } from "./fileUpload/partials/FileSelectedCard";
import { FilePreviewModal } from "./fileUpload/partials/FilePreviewModal";
import { FormFieldLabel } from "./FormFieldLabel";
import { cn } from "@app/utilities/cn";
import {
  createObjectUrl,
  isAcceptedFileType,
  isImageFile,
  revokeObjectUrl,
  validateFileCount,
  validateFileSize,
  formatMaxFileSizeLabel,
} from "./fileUpload/fileUpload.utils";
import type { UploadPreviewItem } from "./fileUpload/fileUpload.utils";

interface MultiFileUploadProps {
  label?: string;
  required?: boolean;
  disabled?: boolean;
  accept?: string;
  maxSizeMB?: number;
  maxFiles?: number;
  helperText?: ReactNode;
  previewable?: boolean;
  removable?: boolean;
  replaceable?: boolean;
  enableDocumentPreview?: boolean;
  dropZoneTitle?: string;
  error?: string;
  onErrorChange?: (error: string) => void;
  onFilesChange?: (files: File[]) => void;
  /** Files shown on mount; changes after mount are ignored (remount with a new `key` to reset). */
  initialFiles?: File[];
  className?: string;
  gridClassName?: string;
}

export function MultiFileUpload({
  label = "Multiple files",
  required = false,
  disabled,
  accept = ".pdf,.doc,.docx,.xls,.xlsx,.csv,.txt,.png,.jpg,.jpeg",
  maxSizeMB = 10,
  maxFiles = 10,
  dropZoneTitle = "Add files",
  error: propError,
  onErrorChange,
  helperText,
  previewable = true,
  removable = true,
  replaceable = true,
  enableDocumentPreview = true,
  onFilesChange,
  initialFiles,
  className,
  gridClassName,
}: MultiFileUploadProps) {
  const reactId = useId().replace(/:/g, "");
  const inputBase = `multi-file-${reactId}`;
  const [items, setItems] = useState<UploadPreviewItem[]>(() =>
    (initialFiles ?? []).map((file) => ({ file, url: createObjectUrl(file), isImage: isImageFile(file) })),
  );
  const [activeIndex, setActiveIndex] = useState(0);
  const [previewOpen, setPreviewOpen] = useState(false);
  const [error, setError] = useState("");
  const itemsRef = useRef<UploadPreviewItem[]>([]);

  const handleDropZoneClick = () => {
    if (required && items.length === 0) {
      const msg = "This field is required";
      setError(msg);
      onErrorChange?.(msg);
    }
  };

  const addFiles = (files: File[]) => {
    if (!files.length) {return;}
    setItems((prev) => {
      const available = maxFiles - prev.length;
      if (available <= 0) {
        const msg = `Maximum ${maxFiles} ${maxFiles === 1 ? "file" : "files"} allowed.`;
        setError(msg);
        onErrorChange?.(msg);
        return prev;
      }
      const consideredFiles = files.slice(0, available);
      const accepted = consideredFiles.filter((file) =>
        isAcceptedFileType(file, accept),
      );
      const hasInvalidType = accepted.length !== consideredFiles.length;
      const sized = accepted.filter((file) =>
        validateFileSize(file, maxSizeMB),
      );
      const hasInvalidSize = sized.length !== accepted.length;
      if (
        !validateFileCount([...prev.map((i) => i.file), ...sized], maxFiles)
      ) {
        const msg = `Maximum ${maxFiles} ${maxFiles === 1 ? "file" : "files"} allowed.`;
        setError(msg);
        onErrorChange?.(msg);
        return prev;
      }
      if (hasInvalidType) {
        const msg = "Invalid file format. Please upload a supported file.";
        setError(msg);
        onErrorChange?.(msg);
      } else if (hasInvalidSize) {
        const msg = `File size exceeds the allowed limit of ${formatMaxFileSizeLabel(maxSizeMB)}.`;
        setError(msg);
        onErrorChange?.(msg);
      } else {
        setError("");
        onErrorChange?.("");
      }
      const next = [
        ...prev,
        ...sized.map((file) => ({
          file,
          url: createObjectUrl(file),
          isImage: isImageFile(file),
        })),
      ];
      onFilesChange?.(next.map((item) => item.file));
      return next;
    });
  };

  const removeAt = (index: number) => {
    setItems((prev) => {
      if (index < 0 || index >= prev.length) {return prev;}
      const target = prev[index];
      revokeObjectUrl(target?.url);
      const next = prev.filter((_, i) => i !== index);
      onFilesChange?.(next.map((item) => item.file));
      if (required && next.length === 0) {
        const msg = "This field is required";
        setError(msg);
        onErrorChange?.(msg);
      }
      setActiveIndex((current) => {
        if (!next.length) {return 0;}
        if (current > index) {return current - 1;}
        if (current === index) {return Math.min(index, next.length - 1);}
        return current;
      });
      if (!next.length) {setPreviewOpen(false);}
      return next;
    });
  };

  const replaceAt = (index: number, files: File[]) => {
    const nextFile = files[0];
    if (!nextFile) {return;}
    if (!isAcceptedFileType(nextFile, accept)) {
      const msg = "Invalid file format. Please upload a supported file.";
      setError(msg);
      onErrorChange?.(msg);
      return;
    }
    if (!validateFileSize(nextFile, maxSizeMB)) {
      const msg = `File size exceeds the allowed limit of ${formatMaxFileSizeLabel(maxSizeMB)}.`;
      setError(msg);
      onErrorChange?.(msg);
      return;
    }
    setItems((prev) => {
      if (index < 0 || index >= prev.length) {return prev;}
      revokeObjectUrl(prev[index]?.url);
      const replacement: UploadPreviewItem = {
        file: nextFile,
        url: createObjectUrl(nextFile),
        isImage: isImageFile(nextFile),
      };
      const next = prev.map((item, idx) =>
        idx === index ? replacement : item,
      );
      onFilesChange?.(next.map((item) => item.file));
      setError("");
      onErrorChange?.("");
      return next;
    });
  };

  const previewItems = useMemo(() => items, [items]);

  useEffect(() => {
    itemsRef.current = items;
  }, [items]);

  useEffect(() => {
    return () => {
      itemsRef.current.forEach((item) => { revokeObjectUrl(item.url); });
    };
  }, []);

  const displayError = propError || error;

  return (
    <div className={cn("flex flex-col gap-2 w-full", className)}>
      {label ? <FormFieldLabel label={label} required={required} /> : null}
      <div
        className={cn(
          "grid gap-2 w-full",
          maxFiles === 1
            ? "grid-cols-1"
            : "grid-cols-1 sm:grid-cols-[repeat(auto-fill,minmax(240px,1fr))]",
          gridClassName,
        )}
      >
        {items.map((item, idx) => (
          <FileSelectedCard
            key={`${item.file.name}-${idx}`}
            file={item.file}
            disabled={disabled}
            canPreview={previewable}
            removable={removable}
            replaceable={replaceable}
            previewMode="compact"
            onPreview={() => {
              setActiveIndex(idx);
              setPreviewOpen(true);
            }}
            onReplace={(files) => { replaceAt(idx, files); }}
            onRemove={() => { removeAt(idx); }}
            replaceInputId={`${inputBase}-replace-${idx}`}
            accept={accept}
          />
        ))}
        {items.length < maxFiles ? (
          <FileDropZone
            id={`${inputBase}-upload`}
            title={dropZoneTitle}
            description={`Max ${formatMaxFileSizeLabel(maxSizeMB)} · Up to ${maxFiles} ${maxFiles === 1 ? "file" : "files"}`}
            accept={accept}
            multiple={maxFiles > 1}
            compact
            disabled={disabled}
            error={Boolean(displayError)}
            onClick={handleDropZoneClick}
            onFiles={addFiles}
          />
        ) : null}
      </div>
      {helperText ? (
        <p className="text-xs text-foreground-muted">{helperText}</p>
      ) : null}
      {displayError ? <p className="text-xs text-danger-500">{displayError}</p> : null}
      <FilePreviewModal
        isOpen={previewOpen}
        items={previewItems}
        currentIndex={activeIndex}
        onClose={() => { setPreviewOpen(false); }}
        onIndexChange={setActiveIndex}
        onRemoveCurrent={(index) => { removeAt(index); }}
        enableDocumentPreview={enableDocumentPreview}
      />
    </div>
  );
}
