import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import {
  Activity, BadgePercent, BookOpen, BookUser, Briefcase, Building, CalendarCheck, CalendarDays, Church, Circle, ClipboardCheck, ClipboardList, CreditCard, Database, FileText,
  Gavel, Gift, Globe, Group, Handshake, HeartHandshake, House, IdCard, Image as ImageIcon, Landmark, LayoutDashboard, ListChecks, ListTodo, Map, MapPin, Megaphone, Mic,
  Percent, School, Settings, ShieldCheck, Store, Tag, Tags, Ticket, TicketCheck, UserCheck, Users, UsersRound, Video, Wallet,
  BookMarked, BookOpenText, Calendar, CalendarClock, Clock, Cross, ExternalLink, FilePen, Flame, GraduationCap, HeartPulse, Music, RefreshCw, University, UserPlus, UserRound,
} from '@app/components/icons/fontAwesome'

/**
 * The icons a menu from the API may name (`{Schema}.ModuleFeature.Icon`). An unknown name shows a neutral dot, so a new menu entry never
 * breaks the sidebar; add its icon here when a feature with a new icon is seeded. `Building2` (the Event seed) has no icon of that name in
 * lucide-react 1.x and shows `Building`.
 */
const ICONS: Record<string, AppIconComponent> = {
  Activity, BadgePercent, BookOpen, BookUser, Briefcase, Building, Building2: Building, CalendarCheck, CalendarDays, Church, ClipboardCheck, ClipboardList, CreditCard, Database,
  FileText, Gavel, Gift, Globe, Group, Handshake, HeartHandshake, House, IdCard, Image: ImageIcon, Landmark, LayoutDashboard, ListChecks, ListTodo, Map, MapPin, Megaphone, Mic,
  Percent, School, Settings, ShieldCheck, Store, Tag, Tags, Ticket, TicketCheck, UserCheck, Users, UsersRound, Video, Wallet,
  BookMarked, BookOpenText, Calendar, CalendarClock, Clock, Cross, ExternalLink, FilePen, Flame, GraduationCap, HeartPulse, Music, RefreshCw, University, UserPlus, UserRound,
}

/** The icon of a menu entry. */
export const navIcon = (name: string | null): AppIconComponent => (name ? ICONS[name] : undefined) ?? Circle
