import axiosClient from "./axiosClient";

export const getCsrfToken = async () => {
  const response = await axiosClient.get("/auth/csrf-token");
  return response.data.token;
};

export const logoutApi = async () => {
  const csrfToken = await getCsrfToken();
  const response = await axiosClient.post(
    "/auth/logout",
    {},
    {
      headers: {
        "X-CSRF-TOKEN": csrfToken,
      },
    },
  );
  return response.data;
};

export const loginApi = async (email, password) => {
  const csrfToken = await getCsrfToken();
  const response = await axiosClient.post(
    "/auth/login",
    {
      email,
      password,
    },
    {
      headers: {
        "X-CSRF-TOKEN": csrfToken,
      },
    },
  );
  return response.data;
};

export const registerApi = async (firstName, lastName, email, password) => {
  const csrfToken = await getCsrfToken();
  const response = await axiosClient.post(
    "/auth/register",
    {
      firstName,
      lastName,
      email,
      password,
    },
    {
      headers: {
        "X-CSRF-TOKEN": csrfToken,
      },
    },
  );
  return response.data;
};

export const confirmEmailApi = async (userId, token) => {
  const response = await axiosClient.get("/auth/confirm-email", {
    params: { userId, token },
  });
  return response.data;
};

export const forgotPasswordApi = async (email) => {
  const csrfToken = await getCsrfToken();
  const response = await axiosClient.post(
    "/auth/forgot-password",
    {
      email,
    },
    {
      headers: {
        "X-CSRF-TOKEN": csrfToken,
      },
    },
  );
  return response.data;
};

export const resetPasswordApi = async (userId, token, password) => {
  const csrfToken = await getCsrfToken();
  const response = await axiosClient.post(
    "/auth/reset-password",
    {
      userId,
      token,
      password,
    },
    {
      headers: {
        "X-CSRF-TOKEN": csrfToken,
      },
    },
  );
  return response.data;
};

export const getCurrentUser = async () => {
  const response = await axiosClient.get("/auth/me");
  return response.data;
};
