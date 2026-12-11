import {
  AlignCenter, AlignJustify, AlignLeft, AlignRight, Bold, Calendar, CalendarClock, Check, ChevronDown, ChevronLeft, ChevronRight, CircleAlert, CircleX, Clock, Download, ExternalLink, Expand, Eye, EyeOff, File,
  FileImage, FileSpreadsheet, FileText, ImagePlus, Image as ImageIcon, IndentDecrease, IndentIncrease, Italic, Link, Link2Off, List, ListOrdered, Loader2, Minimize2, Palette, Plus, Quote, Redo2, RefreshCw, Search, Sparkles, Strikethrough, Trash2,
  Type, ZoomOut, Underline, Undo2, Upload, X, type AppIconComponent,
} from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

/** The icons the form controls draw, by the name they ask for. One place maps a name to its icon. */
const ICONS = {
  alertCircle: CircleAlert, alignCenter: AlignCenter, alignJustify: AlignJustify, alignLeft: AlignLeft, alignRight: AlignRight, baseline: Type, blockquote: Quote, bold: Bold, bulletList: List, calendar: Calendar, calendarClock: CalendarClock,
  check: Check, chevronDown: ChevronDown, chevronLeft: ChevronLeft, chevronRight: ChevronRight, clear: X, clock: Clock, download: Download, expand: Expand, externalLink: ExternalLink, eye: Eye, eyeOff: EyeOff, fileIcon: File,
  fileImage: FileImage, filePdf: FileText, fileSpreadsheet: FileSpreadsheet, fileWord: FileText, foreColor: Palette, image: ImageIcon, imagePlus: ImagePlus, indent: IndentIncrease, insertOrderedList: ListOrdered, insertUnorderedList: List,
  italic: Italic, justifyCenter: AlignCenter, justifyFull: AlignJustify, justifyLeft: AlignLeft, justifyRight: AlignRight, link: Link, link2Off: Link2Off, list: List, listOrdered: ListOrdered, loader2: Loader2, minimize: Minimize2,
  numberedList: ListOrdered, outdent: IndentDecrease, palette: Palette, plus: Plus, quote: Quote, redo: Redo2, redo2: Redo2, refreshCw: RefreshCw, search: Search, searchX: ZoomOut, sparkles: Sparkles, strike: Strikethrough, strikeThrough: Strikethrough,
  strikethrough: Strikethrough, trash2: Trash2, underline: Underline, undo: Undo2, undo2: Undo2, unlink: Link2Off, unsupported: File, upload: Upload, x: X, xCircle: CircleX, h3: Type,
} satisfies Record<string, AppIconComponent>

export type AppIconName = keyof typeof ICONS

const SIZES = { xs: 12, sm: 16, md: 20, lg: 24, controlField: 16, controlClear: 14, controlChevron: 16 } as const

export interface AppIconProps {
  name: AppIconName
  /** A preset (`xs` 12, `sm` 16, `md` 20, `lg` 24) or a pixel size. */
  size?: keyof typeof SIZES | number
  /** The icon only decorates (hidden from a screen reader). */
  decorative?: boolean
  className?: string
}

/** One icon of the form controls: an icon by name, sized by a preset or pixels. */
export function AppIcon({ name, size = 'md', decorative = true, className }: AppIconProps) {
  const Component = ICONS[name]
  const px = typeof size === 'number' ? size : SIZES[size]
  return <Component width={px} height={px} aria-hidden={decorative || undefined} className={cn('shrink-0', className)} />
}
