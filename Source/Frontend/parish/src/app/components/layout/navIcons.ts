import type { LucideIcon } from 'lucide-react'
import {
  BookOpen, Briefcase, CalendarDays, Church, Circle, ClipboardList, Database, FileText, Gavel, Group, HeartHandshake, House, Landmark, LayoutDashboard, Map, Megaphone, School, Settings,
  ShieldCheck, Users, UsersRound,
} from 'lucide-react'

/**
 * The icons a menu from the API may name (`Diocese.ModuleFeature.Icon`). An unknown name shows a neutral dot, so a new menu entry never
 * breaks the sidebar; add its icon here when a feature with a new icon is seeded.
 */
const ICONS: Record<string, LucideIcon> = {
  BookOpen, Briefcase, CalendarDays, Church, ClipboardList, Database, FileText, Gavel, Group, HeartHandshake, House, Landmark, LayoutDashboard, Map, Megaphone, School, Settings,
  ShieldCheck, Users, UsersRound,
}

/** The lucide icon of a menu entry. */
export const navIcon = (name: string | null): LucideIcon => (name ? ICONS[name] : undefined) ?? Circle
