import { createBrowserRouter, Navigate } from "react-router-dom";
import AppLayout from "../components/layout/AppLayout";
import OverviewPage from "../features/dashboard/OverviewPage";
import LiveMonitoringPage from "../features/monitoring/LiveMonitoringPage";
import GasMonitoringPage from "../features/gas/GasMonitoringPage";
import WeatherMonitoringPage from "../features/weather/WeatherMonitoringPage";
import DeviceStatusPage from "../features/devices/DeviceStatusPage";
import SettingsPage from "../features/settings/SettingsPage";

export const router = createBrowserRouter([
  {
    path: "/",
    element: <AppLayout />,
    children: [
      { index: true, element: <Navigate to="/dashboard" replace /> },
      { path: "dashboard", element: <OverviewPage /> },
      { path: "monitoring/live", element: <LiveMonitoringPage /> },
      { path: "gas", element: <GasMonitoringPage /> },
      { path: "weather", element: <WeatherMonitoringPage /> },
      { path: "devices", element: <DeviceStatusPage /> },
      { path: "settings", element: <SettingsPage /> },
      { path: "*", element: <Navigate to="/dashboard" replace /> },
    ],
  },
]);
