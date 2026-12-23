import { Navigate, replace } from "react-router";
import { useAuth } from "../context/AuthContext";
import Dashboard from "../pages/Dashboard";
import LoginPage from "../pages/LoginPage";
import SessionStatus from "./SessionStatus";

export default function HomeRoute() {
  const { isAuthenticated, isLoading } = useAuth();

  if (isLoading) {
    return <SessionStatus>Loading Session...</SessionStatus>;
  }

  return isAuthenticated ? (
    <Navigate to={"/dashboard"} replace />
  ) : (
    <Navigate to={"/login"} replace />
  );
}
