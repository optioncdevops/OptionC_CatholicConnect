import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import type { IconDefinition } from '@fortawesome/fontawesome-svg-core'
import type { FontAwesomeIconProps } from '@fortawesome/react-fontawesome'
import type { ReactElement } from 'react'
import {
  faAddressBook,
  faAlignCenter,
  faAlignJustify,
  faAlignLeft,
  faAlignRight,
  faAnglesLeft,
  faAnglesRight,
  faArrowDown,
  faArrowLeft,
  faArrowRight,
  faArrowTrendDown,
  faArrowTrendUp,
  faArrowUp,
  faArrowUpRightFromSquare,
  faArrowsRotate,
  faAward,
  faBan,
  faBars,
  faBell,
  faBold,
  faDroplet,
  faFire,
  faRing,
  faWheatAwn,
  faBookBookmark,
  faBookOpen,
  faBookOpenReader,
  faBoxArchive,
  faBoxOpen,
  faBriefcase,
  faBuilding,
  faHospital,
  faBullhorn,
  faCakeCandles,
  faCalendar,
  faCalendarCheck,
  faCalendarDays,
  faCalendarPlus,
  faChartColumn,
  faCheck,
  faCheckDouble,
  faChevronDown,
  faChevronLeft,
  faChevronRight,
  faChurch,
  faCircleCheck,
  faCircleExclamation,
  faCircleInfo,
  faCircleXmark,
  faClipboardCheck,
  faClipboardList,
  faClock,
  faClockRotateLeft,
  faCloudArrowUp,
  faCompress,
  faCopy,
  faCreditCard,
  faCross,
  faDatabase,
  faDownload,
  faEllipsis,
  faEnvelope,
  faEnvelopeCircleCheck,
  faExpand,
  faEye,
  faEyeSlash,
  faFile,
  faFileArrowDown,
  faFileExcel,
  faFileImage,
  faFileLines,
  faFileWord,
  faFilter,
  faFlag,
  faFloppyDisk,
  faFont,
  faGavel,
  faGear,
  faGift,
  faGlobe,
  faGraduationCap,
  faHammer,
  faHandHoldingHeart,
  faHandshake,
  faHashtag,
  faFilePen,
  faHeartPulse,
  faHouse,
  faIdCard,
  faImage,
  faInbox,
  faIndent,
  faItalic,
  faKey,
  faLandmark,
  faLayerGroup,
  faLink,
  faLinkSlash,
  faList,
  faListCheck,
  faListOl,
  faLocationDot,
  faLock,
  faMagnifyingGlass,
  faMagnifyingGlassMinus,
  faMap,
  faMessage,
  faMicrophone,
  faMoon,
  faMusic,
  faNetworkWired,
  faOutdent,
  faPalette,
  faPaperPlane,
  faPenToSquare,
  faPencil,
  faPercent,
  faPhone,
  faPlay,
  faPlus,
  faPowerOff,
  faPrint,
  faQuoteLeft,
  faRepeat,
  faRightFromBracket,
  faRightLeft,
  faRightToBracket,
  faRotateLeft,
  faRotateRight,
  faSchool,
  faShareNodes,
  faShieldHalved,
  faSliders,
  faSpinner,
  faStrikethrough,
  faSun,
  faTableCellsLarge,
  faTableColumns,
  faTag,
  faTags,
  faThumbsDown,
  faThumbsUp,
  faTicket,
  faToggleOff,
  faToggleOn,
  faTrashCan,
  faTriangleExclamation,
  faUnderline,
  faUpDown,
  faUpload,
  faUser,
  faUserCheck,
  faUserGroup,
  faUserMinus,
  faUserPlus,
  faUsers,
  faUsersRectangle,
  faVideo,
  faWallet,
  faWandMagicSparkles,
  faXmark,
} from '@fortawesome/free-solid-svg-icons'
import {
  faCircle as faCircleRegular,
} from '@fortawesome/free-regular-svg-icons'

import {
  faArrowRightArrowLeft,
  faStar,
  faCartShopping,
  faBarcode,
  faCoins,
  faCirclePause,
  faChevronUp,
  faCalculator,
  faImages,
  faFileArrowUp,
  faCalendarXmark,
  faCircleArrowDown,
  faCircleArrowUp,
  faBellSlash,
  faAnglesUp,
  faSort,
  faCircleQuestion,
  faDollarSign,
  faHandHoldingDollar,
  faHeart,
  faReply,
  faSquare,
  faUserGear,
  faNoteSticky,
  faBook,
  faCircleDollarToSlot,
} from '@fortawesome/free-solid-svg-icons'
import { faStar as faStarOutline } from '@fortawesome/free-regular-svg-icons'

/** The props an icon takes: a class (size and colour come from the text), an optional pixel size and the usual accessibility attributes. */
export interface IconProps {
  className?: string
  style?: FontAwesomeIconProps['style']
  /** A pixel size; most callers size the icon with a `size-*` class instead. */
  size?: number | string
  width?: number | string
  height?: number | string
  role?: string
  'aria-hidden'?: boolean | 'true' | 'false'
  'aria-label'?: string
}

/** What every icon of this module is: a component that takes `IconProps`. */
export type AppIconComponent = (props: IconProps) => ReactElement

/** One Font Awesome Free icon as a component: it draws the SVG in the current text colour and is hidden from a screen reader unless it has a label. */
const make = (icon: IconDefinition, name: string): AppIconComponent => {
  const Component = ({ className, style, size, width, height, ...aria }: IconProps) => {
    const w = width ?? size
    const h = height ?? size
    return <FontAwesomeIcon icon={icon} className={className} style={w === undefined && h === undefined ? style : { width: w, height: h, ...style }} {...aria} />
  }
  Component.displayName = name
  return Component
}

export const Activity = make(faHeartPulse, 'Activity')
export const AlertCircle = make(faCircleExclamation, 'AlertCircle')
export const AlertTriangle = make(faTriangleExclamation, 'AlertTriangle')
export const AlignCenter = make(faAlignCenter, 'AlignCenter')
export const AlignJustify = make(faAlignJustify, 'AlignJustify')
export const AlignLeft = make(faAlignLeft, 'AlignLeft')
export const AlignRight = make(faAlignRight, 'AlignRight')
export const Archive = make(faBoxArchive, 'Archive')
export const ArchiveRestore = make(faBoxOpen, 'ArchiveRestore')
export const ArrowDown = make(faArrowDown, 'ArrowDown')
export const ArrowLeft = make(faArrowLeft, 'ArrowLeft')
export const ArrowRight = make(faArrowRight, 'ArrowRight')
export const ArrowRightLeft = make(faRightLeft, 'ArrowRightLeft')
export const ArrowUp = make(faArrowUp, 'ArrowUp')
export const ArrowUpDown = make(faUpDown, 'ArrowUpDown')
export const ArrowUpRight = make(faArrowRight, 'ArrowUpRight')
export const Award = make(faAward, 'Award')
export const BadgePercent = make(faPercent, 'BadgePercent')
export const Ban = make(faBan, 'Ban')
export const Bell = make(faBell, 'Bell')
export const BellRing = make(faBell, 'BellRing')
export const Bold = make(faBold, 'Bold')
export const BookMarked = make(faBookBookmark, 'BookMarked')
export const BookOpen = make(faBookOpen, 'BookOpen')
export const BookOpenText = make(faBookOpenReader, 'BookOpenText')
export const BookUser = make(faAddressBook, 'BookUser')
export const Briefcase = make(faBriefcase, 'Briefcase')
export const Building = make(faBuilding, 'Building')
export const Building2 = make(faBuilding, 'Building2')
export const Cake = make(faCakeCandles, 'Cake')
export const Calendar = make(faCalendar, 'Calendar')
export const CalendarCheck = make(faCalendarCheck, 'CalendarCheck')
export const CalendarClock = make(faCalendarDays, 'CalendarClock')
export const CalendarDays = make(faCalendarDays, 'CalendarDays')
export const CalendarPlus = make(faCalendarPlus, 'CalendarPlus')
export const ChartColumn = make(faChartColumn, 'ChartColumn')
export const Check = make(faCheck, 'Check')
export const CheckCheck = make(faCheckDouble, 'CheckCheck')
export const CheckCircle2 = make(faCircleCheck, 'CheckCircle2')
export const ChevronDown = make(faChevronDown, 'ChevronDown')
export const ChevronLeft = make(faChevronLeft, 'ChevronLeft')
export const ChevronRight = make(faChevronRight, 'ChevronRight')
export const ChevronsLeft = make(faAnglesLeft, 'ChevronsLeft')
export const ChevronsRight = make(faAnglesRight, 'ChevronsRight')
export const Church = make(faChurch, 'Church')
export const Circle = make(faCircleRegular, 'Circle')
export const CircleAlert = make(faCircleExclamation, 'CircleAlert')
export const CircleCheck = make(faCircleCheck, 'CircleCheck')
export const CircleDashed = make(faCircleRegular, 'CircleDashed')
export const CircleX = make(faCircleXmark, 'CircleX')
export const ClipboardCheck = make(faClipboardCheck, 'ClipboardCheck')
export const ClipboardList = make(faClipboardList, 'ClipboardList')
export const Clock = make(faClock, 'Clock')
export const Columns3 = make(faTableColumns, 'Columns3')
export const Copy = make(faCopy, 'Copy')
export const CreditCard = make(faCreditCard, 'CreditCard')
export const Cross = make(faCross, 'Cross')
export const Database = make(faDatabase, 'Database')
export const Download = make(faDownload, 'Download')
export const Expand = make(faExpand, 'Expand')
export const ExternalLink = make(faArrowUpRightFromSquare, 'ExternalLink')
export const Eye = make(faEye, 'Eye')
export const EyeOff = make(faEyeSlash, 'EyeOff')
export const File = make(faFile, 'File')
export const FileDown = make(faFileArrowDown, 'FileDown')
export const FileImage = make(faFileImage, 'FileImage')
export const FileSpreadsheet = make(faFileExcel, 'FileSpreadsheet')
export const FileText = make(faFileLines, 'FileText')
export const FileWord = make(faFileWord, 'FileWord')
export const Filter = make(faFilter, 'Filter')
export const Flag = make(faFlag, 'Flag')
export const Gavel = make(faGavel, 'Gavel')
export const Gift = make(faGift, 'Gift')
export const Globe = make(faGlobe, 'Globe')
export const GraduationCap = make(faGraduationCap, 'GraduationCap')
export const Group = make(faUsersRectangle, 'Group')
export const Hammer = make(faHammer, 'Hammer')
export const HandHeart = make(faHandHoldingHeart, 'HandHeart')
export const Handshake = make(faHandshake, 'Handshake')
export const Hash = make(faHashtag, 'Hash')
export const HeartHandshake = make(faHandshake, 'HeartHandshake')
export const History = make(faClockRotateLeft, 'History')
export const Home = make(faHouse, 'Home')
export const House = make(faHouse, 'House')
export const IdCard = make(faIdCard, 'IdCard')
export const Image = make(faImage, 'Image')
export const ImageOff = make(faImage, 'ImageOff')
export const ImagePlus = make(faImage, 'ImagePlus')
export const Inbox = make(faInbox, 'Inbox')
export const IndentDecrease = make(faOutdent, 'IndentDecrease')
export const IndentIncrease = make(faIndent, 'IndentIncrease')
export const Info = make(faCircleInfo, 'Info')
export const Italic = make(faItalic, 'Italic')
export const KeyRound = make(faKey, 'KeyRound')
export const FilePen = make(faFilePen, 'FilePen')
export const HeartPulse = make(faHeartPulse, 'HeartPulse')
export const Droplet = make(faDroplet, 'Droplet')
export const Flame = make(faFire, 'Flame')
export const Landmark = make(faLandmark, 'Landmark')
export const Ring = make(faRing, 'Ring')
export const Wheat = make(faWheatAwn, 'Wheat')
export const Music = make(faMusic, 'Music')
export const University = make(faHospital, 'University')
export const Layers = make(faLayerGroup, 'Layers')
export const LayoutDashboard = make(faTableCellsLarge, 'LayoutDashboard')
export const Link = make(faLink, 'Link')
export const Link2Off = make(faLinkSlash, 'Link2Off')
export const List = make(faList, 'List')
export const ListChecks = make(faListCheck, 'ListChecks')
export const ListOrdered = make(faListOl, 'ListOrdered')
export const ListTodo = make(faListCheck, 'ListTodo')
export const Loader2 = make(faSpinner, 'Loader2')
export const Lock = make(faLock, 'Lock')
export const LogIn = make(faRightToBracket, 'LogIn')
export const LogOut = make(faRightFromBracket, 'LogOut')
export const Mail = make(faEnvelope, 'Mail')
export const MailCheck = make(faEnvelopeCircleCheck, 'MailCheck')
export const Map = make(faMap, 'Map')
export const MapPin = make(faLocationDot, 'MapPin')
export const Maximize2 = make(faExpand, 'Maximize2')
export const Megaphone = make(faBullhorn, 'Megaphone')
export const Menu = make(faBars, 'Menu')
export const MessageSquarePlus = make(faMessage, 'MessageSquarePlus')
export const MessageSquareText = make(faMessage, 'MessageSquareText')
export const Mic = make(faMicrophone, 'Mic')
export const Minimize2 = make(faCompress, 'Minimize2')
export const Moon = make(faMoon, 'Moon')
export const MoreHorizontal = make(faEllipsis, 'MoreHorizontal')
export const Network = make(faNetworkWired, 'Network')
export const NotebookPen = make(faPenToSquare, 'NotebookPen')
export const Palette = make(faPalette, 'Palette')
export const PanelLeftClose = make(faAnglesLeft, 'PanelLeftClose')
export const PanelLeftOpen = make(faAnglesRight, 'PanelLeftOpen')
export const Pencil = make(faPencil, 'Pencil')
export const PencilLine = make(faPenToSquare, 'PencilLine')
export const Percent = make(faPercent, 'Percent')
export const Phone = make(faPhone, 'Phone')
export const Play = make(faPlay, 'Play')
export const Plus = make(faPlus, 'Plus')
export const Power = make(faPowerOff, 'Power')
export const PowerOff = make(faPowerOff, 'PowerOff')
export const Printer = make(faPrint, 'Printer')
export const Quote = make(faQuoteLeft, 'Quote')
export const Redo2 = make(faRotateRight, 'Redo2')
export const RefreshCw = make(faArrowsRotate, 'RefreshCw')
export const Repeat = make(faRepeat, 'Repeat')
export const RotateCcw = make(faRotateLeft, 'RotateCcw')
export const Save = make(faFloppyDisk, 'Save')
export const School = make(faSchool, 'School')
export const Search = make(faMagnifyingGlass, 'Search')
export const Send = make(faPaperPlane, 'Send')
export const Settings = make(faGear, 'Settings')
export const Share2 = make(faShareNodes, 'Share2')
export const ShieldCheck = make(faShieldHalved, 'ShieldCheck')
export const SlidersHorizontal = make(faSliders, 'SlidersHorizontal')
export const Sparkles = make(faWandMagicSparkles, 'Sparkles')
export const Strikethrough = make(faStrikethrough, 'Strikethrough')
export const Sun = make(faSun, 'Sun')
export const Tag = make(faTag, 'Tag')
export const Tags = make(faTags, 'Tags')
export const ThumbsDown = make(faThumbsDown, 'ThumbsDown')
export const ThumbsUp = make(faThumbsUp, 'ThumbsUp')
export const Ticket = make(faTicket, 'Ticket')
export const TicketCheck = make(faTicket, 'TicketCheck')
export const ToggleOff = make(faToggleOff, 'ToggleOff')
export const ToggleOn = make(faToggleOn, 'ToggleOn')
export const Trash2 = make(faTrashCan, 'Trash2')
export const TrendingDown = make(faArrowTrendDown, 'TrendingDown')
export const TrendingUp = make(faArrowTrendUp, 'TrendingUp')
export const TriangleAlert = make(faTriangleExclamation, 'TriangleAlert')
export const Type = make(faFont, 'Type')
export const Underline = make(faUnderline, 'Underline')
export const Undo2 = make(faRotateLeft, 'Undo2')
export const Upload = make(faUpload, 'Upload')
export const UploadCloud = make(faCloudArrowUp, 'UploadCloud')
export const UserCheck = make(faUserCheck, 'UserCheck')
export const UserMinus = make(faUserMinus, 'UserMinus')
export const UserPlus = make(faUserPlus, 'UserPlus')
export const UserRound = make(faUser, 'UserRound')
export const Users = make(faUsers, 'Users')
export const UsersRound = make(faUserGroup, 'UsersRound')
export const Video = make(faVideo, 'Video')
export const Wallet = make(faWallet, 'Wallet')
export const X = make(faXmark, 'X')
export const XCircle = make(faCircleXmark, 'XCircle')
export const ZoomOut = make(faMagnifyingGlassMinus, 'ZoomOut')
export const ArrowLeftRight = make(faArrowRightArrowLeft, 'ArrowLeftRight')
export const Star = make(faStar, 'Star')
export const ShoppingCart = make(faCartShopping, 'ShoppingCart')
export const ScanLine = make(faBarcode, 'ScanLine')
export const Coins = make(faCoins, 'Coins')
export const CirclePause = make(faCirclePause, 'CirclePause')
export const ChevronUp = make(faChevronUp, 'ChevronUp')
export const Calculator = make(faCalculator, 'Calculator')
export const MessageSquare = make(faMessage, 'MessageSquare')
export const Images = make(faImages, 'Images')
export const FileUp = make(faFileArrowUp, 'FileUp')
export const CalendarX = make(faCalendarXmark, 'CalendarX')
export const ArrowDownCircle = make(faCircleArrowDown, 'ArrowDownCircle')
export const ArrowUpCircle = make(faCircleArrowUp, 'ArrowUpCircle')
export const BellOff = make(faBellSlash, 'BellOff')
export const ChevronsDownUp = make(faAnglesUp, 'ChevronsDownUp')
export const ChevronsUpDown = make(faSort, 'ChevronsUpDown')
export const CircleHelp = make(faCircleQuestion, 'CircleHelp')
export const DollarSign = make(faDollarSign, 'DollarSign')
export const HandCoins = make(faHandHoldingDollar, 'HandCoins')
export const Heart = make(faHeart, 'Heart')
export const Reply = make(faReply, 'Reply')
export const Square = make(faSquare, 'Square')
export const UserCog = make(faUserGear, 'UserCog')
export const WalletCards = make(faWallet, 'WalletCards')
export const User = make(faUser, 'User')
export const NotepadText = make(faNoteSticky, 'NotepadText')
export const NotebookText = make(faBook, 'NotebookText')
export const LayoutGrid = make(faTableCellsLarge, 'LayoutGrid')
export const FileBarChart = make(faChartColumn, 'FileBarChart')
export const Cog = make(faGear, 'Cog')
export const CircleDollarSign = make(faCircleDollarToSlot, 'CircleDollarSign')
export const StarOff = make(faStarOutline, 'StarOff')
