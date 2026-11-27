import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import {
  Activity, BadgePercent, Bell, BookOpen, BookUser, Briefcase, Building, CalendarCheck, CalendarDays, Church, Circle, CircleDollarSign, CircleHelp, ClipboardCheck, ClipboardList, Cog,
  CreditCard, Database, DollarSign, FileBarChart, FileText, Gavel, Gift, Globe, Group, HandCoins, HandHeart, Handshake, Heart, HeartHandshake, House, IdCard, Image as ImageIcon,
  Landmark, Layers, LayoutDashboard, LayoutGrid, ListChecks, ListTodo, Map, MapPin, Megaphone, Mic, NotebookPen, NotebookText, NotepadText, Network, Percent, School, Settings,
  ShieldCheck, SlidersHorizontal, Tag, Tags, ThumbsUp, Ticket, TicketCheck, User, UserCheck, UserCog, UserRound, Users, UsersRound, Video, Wallet,
} from '@app/components/icons/fontAwesome'
import { toPascalCase } from '@app/utilities/valueConvert'

/**
 * The icons a menu from the API may name (`{Schema}.ModuleFeature.Icon`; the Donor menu, `Donor.Menu_List.Icons`, names them in kebab-case, `building-2`).
 * An unknown name shows a neutral dot, so a new menu entry never breaks the sidebar; add its icon here when a feature with a new icon is seeded.
 * `Building2` shows `Building`.
 */
const ICONS: Record<string, AppIconComponent> = {
  Activity, BadgePercent, Bell, BookOpen, BookUser, Briefcase, Building, Building2: Building, CalendarCheck, CalendarDays, Church, CircleDollarSign, CircleHelp, ClipboardCheck,
  ClipboardList, Cog, CreditCard, Database, DollarSign, FileBarChart, FileText, Gavel, Gift, Globe, Group, HandCoins, HandHeart, Handshake, Heart, HeartHandshake, House, IdCard,
  Image: ImageIcon, Landmark, Layers, LayoutDashboard, LayoutGrid, ListChecks, ListTodo, Map, MapPin, Megaphone, Mic, NotebookPen, NotebookText, NotepadText, Network, Percent,
  School, Settings, ShieldCheck, SlidersHorizontal, Tag, Tags, ThumbsUp, Ticket, TicketCheck, User, UserCheck, UserCog, UserRound, Users, UsersRound, Video, Wallet,
}

/** The icon of a menu entry. */
export const navIcon = (name: string | null): AppIconComponent => (name ? ICONS[name] ?? ICONS[toPascalCase(name)] : undefined) ?? Circle
