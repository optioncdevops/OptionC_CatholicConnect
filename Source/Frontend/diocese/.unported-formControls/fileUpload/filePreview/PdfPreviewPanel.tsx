import { useEffect, useMemo, useState } from "react";
import { Document, Page, pdfjs } from "react-pdf";
import { cn } from "@app/utilities/cn";
import { themeCardMutedSurfaceClass } from "@designSystem/theme/styles/componentStyle";
import type { UploadPreviewItem } from "../fileUpload.utils";
import { createObjectUrl, revokeObjectUrl } from "../fileUpload.utils";
import { useResolvedPreviewBlob } from "./useResolvedPreviewBlob";
import "react-pdf/dist/Page/AnnotationLayer.css";
import "react-pdf/dist/Page/TextLayer.css";
//import pdfWorkerUrl from "pdfjs-dist/build/pdf.worker.min.mjs?url";

// pdfjs.GlobalWorkerOptions.workerSrc = pdfWorkerUrl; commented bcz the version mismatch error
pdfjs.GlobalWorkerOptions.workerSrc = `https://unpkg.com/pdfjs-dist@${pdfjs.version}/build/pdf.worker.min.mjs`;

interface PdfPreviewPanelProps {
  item: UploadPreviewItem;
  zoom: number;
  viewMode: "fit" | "actual";
}

export function PdfPreviewPanel({
  item,
  zoom,
  viewMode,
}: PdfPreviewPanelProps) {
  const { resolved, loading, error } = useResolvedPreviewBlob(item);
  const [numPages, setNumPages] = useState(0);
  const [loadError, setLoadError] = useState<string | null>(null);

  const pdfSource = useMemo(() => {
    if (!resolved) { return null; }
    return createObjectUrl(resolved.blob);
  }, [resolved]);

  useEffect(() => {
    setNumPages(0);
    setLoadError(null);
  }, [item.file, item.url]);

  useEffect(() => {
    return () => {
      if (pdfSource) { revokeObjectUrl(pdfSource); }
    };
  }, [pdfSource]);

  if (loading) {
    return (
      <div className={cn("h-full w-full p-6", themeCardMutedSurfaceClass)}>
        <p className="text-sm text-foreground-muted">Loading PDF…</p>
      </div>
    );
  }

  if (error || !pdfSource) {
    return (
      <div className={cn("h-full w-full p-6", themeCardMutedSurfaceClass)}>
        <p className="text-sm text-foreground-muted">
          {error ?? loadError ?? "Could not load this PDF for preview."}
        </p>
      </div>
    );
  }

  return (
    <div
      className={cn(
        "h-full w-full overflow-auto p-3",
        themeCardMutedSurfaceClass,
      )}
    >
      {loadError ? (
        <p className="p-6 text-sm text-foreground-muted">{loadError}</p>
      ) : (
        <Document
          key={pdfSource}
          file={pdfSource}
          onLoadSuccess={({ numPages: total }) => { setNumPages(total); }}
          onLoadError={(cause) => {
            setLoadError(
              cause instanceof Error
                ? cause.message
                : "Could not load this PDF for preview.",
            );
          }}
          loading={
            <p className="p-6 text-sm text-foreground-muted">Rendering PDF…</p>
          }
          className="mx-auto flex w-full max-w-5xl flex-col items-center gap-4"
        >
          {Array.from({ length: numPages }, (_, index) => (
            <Page
              key={`page-${index + 1}`}
              pageNumber={index + 1}
              scale={zoom}
              width={viewMode === "fit" ? 760 : undefined}
              className="rounded-lg border border-border bg-background shadow-sm"
              renderTextLayer
              renderAnnotationLayer
            />
          ))}
        </Document>
      )}
    </div>
  );
}
